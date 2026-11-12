using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface ITimesheetService
{
    Task<IReadOnlyList<TimesheetListItem>> GetListAsync(TimesheetFilter filter, CancellationToken ct = default);

    Task<Timesheet?> GetAsync(int id, CancellationToken ct = default);

    Task<Timesheet> CreateAsync(int employeeId, DateTime weekStart, CancellationToken ct = default);

    Task SaveAsync(int id, IReadOnlyList<decimal> dailyHours, string? notes, CancellationToken ct = default);

    Task SubmitAsync(int id, CancellationToken ct = default);

    Task ApproveAsync(int id, CancellationToken ct = default);

    Task RejectAsync(int id, string reason, CancellationToken ct = default);
}

public sealed class TimesheetService : ITimesheetService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public TimesheetService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<TimesheetListItem>> GetListAsync(TimesheetFilter filter, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var q = db.Timesheets.AsNoTracking()
            .Include(t => t.Employee).ThenInclude(e => e!.Department)
            .Include(t => t.Entries)
            .AsQueryable();

        if (filter.Status is { } status)
        {
            q = q.Where(t => t.Status == status);
        }

        if (filter.EmployeeId is { } employeeId)
        {
            q = q.Where(t => t.EmployeeId == employeeId);
        }

        if (filter.DepartmentId is { } departmentId)
        {
            q = q.Where(t => t.Employee!.DepartmentId == departmentId);
        }

        var list = await q.OrderByDescending(t => t.WeekStart).ToListAsync(ct);

        return list
            .Select(t => new TimesheetListItem(
                t.Id,
                t.EmployeeId,
                t.Employee!.FullName,
                t.Employee.DepartmentId,
                t.Employee.Department?.Name ?? string.Empty,
                t.WeekStart,
                t.TotalHours,
                t.Status,
                t.SubmittedAt,
                t.ReviewedBy,
                t.RejectionReason))
            .SortForDisplay()
            .ToList();
    }

    public async Task<Timesheet?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var sheet = await db.Timesheets.AsNoTracking()
            .Include(t => t.Employee).ThenInclude(e => e!.Department)
            .Include(t => t.Entries)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (sheet is not null)
        {
            sheet.Entries = sheet.Entries.OrderBy(e => e.WorkDate).ToList();
        }

        return sheet;
    }

    public async Task<Timesheet> CreateAsync(int employeeId, DateTime weekStart, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct)
                       ?? throw new DomainException("Employee not found.");

        if (!CanEditFor(employee))
        {
            throw new DomainException("You can only create timesheets for yourself.");
        }

        if (employee.Status != EmployeeStatus.Active)
        {
            throw new DomainException("Timesheets can only be created for active employees.");
        }

        var monday = Timesheet.StartOfWeek(weekStart);
        if (monday > _clock.Today)
        {
            throw new DomainException("Cannot create a timesheet for a future week.");
        }

        if (await db.Timesheets.AnyAsync(t => t.EmployeeId == employeeId && t.WeekStart == monday, ct))
        {
            throw new DomainException($"A timesheet for the week of {monday:d} already exists.");
        }

        var sheet = new Timesheet
        {
            EmployeeId = employeeId,
            WeekStart = monday,
            Status = TimesheetStatus.Draft
        };

        for (var i = 0; i < Timesheet.DaysPerWeek; i++)
        {
            sheet.Entries.Add(new TimesheetEntry { WorkDate = monday.AddDays(i), Hours = 0m });
        }

        db.Timesheets.Add(sheet);
        await db.SaveChangesAsync(ct);

        db.Audit(_user, _clock, "Create", nameof(Timesheet), sheet.Id, $"{employee.FullName}, week of {monday:yyyy-MM-dd}");
        await db.SaveChangesAsync(ct);

        return sheet;
    }

    public async Task SaveAsync(int id, IReadOnlyList<decimal> dailyHours, string? notes, CancellationToken ct = default)
    {
        if (dailyHours.Count != Timesheet.DaysPerWeek)
        {
            throw new DomainException("A weekly timesheet must have exactly 7 days.");
        }

        foreach (var hours in dailyHours)
        {
            if (hours < 0 || hours > TimesheetEntry.MaxHoursPerDay)
            {
                throw new DomainException("Hours per day must be between 0 and 24.");
            }
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        var sheet = await LoadForUpdate(db, id, ct);

        if (!CanEditFor(sheet.Employee!))
        {
            throw new DomainException("You can only edit your own timesheets.");
        }

        if (!sheet.IsEditable)
        {
            throw new DomainException($"A {sheet.Status.ToString().ToLowerInvariant()} timesheet cannot be edited.");
        }

        var entries = sheet.Entries.OrderBy(e => e.WorkDate).ToList();
        for (var i = 0; i < Timesheet.DaysPerWeek; i++)
        {
            if (i < entries.Count)
            {
                entries[i].Hours = dailyHours[i];
            }
            else
            {
                sheet.Entries.Add(new TimesheetEntry { WorkDate = sheet.WeekStart.AddDays(i), Hours = dailyHours[i] });
            }
        }

        sheet.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        await db.SaveChangesAsync(ct);
    }

    public async Task SubmitAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var sheet = await LoadForUpdate(db, id, ct);

        if (!CanEditFor(sheet.Employee!))
        {
            throw new DomainException("You can only submit your own timesheets.");
        }

        if (!sheet.IsEditable)
        {
            throw new DomainException("Only draft or rejected timesheets can be submitted.");
        }

        if (sheet.TotalHours <= 0)
        {
            throw new DomainException("Enter at least one day of hours before submitting.");
        }

        sheet.Status = TimesheetStatus.Submitted;
        sheet.SubmittedAt = _clock.Now;
        sheet.RejectionReason = null;
        sheet.ReviewedAt = null;
        sheet.ReviewedBy = null;

        db.Audit(_user, _clock, "Submit", nameof(Timesheet), sheet.Id, $"{sheet.TotalHours:0.##} h");
        await db.SaveChangesAsync(ct);
    }

    public async Task ApproveAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var sheet = await LoadForUpdate(db, id, ct);
        EnsureCanReview(sheet);

        sheet.Status = TimesheetStatus.Approved;
        sheet.ReviewedAt = _clock.Now;
        sheet.ReviewedBy = _user.AuditName();
        sheet.RejectionReason = null;

        db.Audit(_user, _clock, "Approve", nameof(Timesheet), sheet.Id, sheet.Employee!.FullName);
        await db.SaveChangesAsync(ct);
    }

    public async Task RejectAsync(int id, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A reason is required to reject a timesheet.");
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        var sheet = await LoadForUpdate(db, id, ct);
        EnsureCanReview(sheet);

        sheet.Status = TimesheetStatus.Rejected;
        sheet.ReviewedAt = _clock.Now;
        sheet.ReviewedBy = _user.AuditName();
        sheet.RejectionReason = reason.Trim();

        db.Audit(_user, _clock, "Reject", nameof(Timesheet), sheet.Id, reason.Trim());
        await db.SaveChangesAsync(ct);
    }

    private static async Task<Timesheet> LoadForUpdate(PayrollDbContext db, int id, CancellationToken ct) =>
        await db.Timesheets
            .Include(t => t.Entries)
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new DomainException("Timesheet not found.");

    private bool CanEditFor(Employee employee) =>
        _user.IsAdmin() || (_user.EmployeeId is { } own && own == employee.Id);

    private void EnsureCanReview(Timesheet sheet)
    {
        if (sheet.Status != TimesheetStatus.Submitted)
        {
            throw new DomainException("Only submitted timesheets can be reviewed.");
        }

        if (_user.IsAdmin())
        {
            return;
        }

        if (!_user.IsManager() || _user.DepartmentId != sheet.Employee!.DepartmentId)
        {
            throw new DomainException("You can only review timesheets of your own department.");
        }

        if (_user.EmployeeId == sheet.EmployeeId)
        {
            throw new DomainException("You cannot approve your own timesheet.");
        }
    }
}

internal static class TimesheetListExtensions
{
    public static IEnumerable<TimesheetListItem> SortForDisplay(this IEnumerable<TimesheetListItem> items) =>
        items.OrderByDescending(i => i.WeekStart).ThenBy(i => i.EmployeeName, StringComparer.CurrentCultureIgnoreCase);
}
