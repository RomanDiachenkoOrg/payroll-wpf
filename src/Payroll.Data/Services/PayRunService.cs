using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IPayRunService
{
    Task<IReadOnlyList<PayRunListItem>> GetAllAsync(CancellationToken ct = default);

    Task<PayRun?> GetAsync(int id, CancellationToken ct = default);

    Task<Payslip?> GetPayslipAsync(int payslipId, CancellationToken ct = default);

    Task<PayRun> CreateAsync(int year, int month, CancellationToken ct = default);

    Task CalculateAsync(int id, CancellationToken ct = default);

    Task ApproveAsync(int id, CancellationToken ct = default);

    Task MarkPaidAsync(int id, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}

public sealed class PayRunService : IPayRunService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly PayslipGenerator _generator;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public PayRunService(
        IDbContextFactory<PayrollDbContext> factory,
        PayslipGenerator generator,
        IUserContext user,
        IClock clock)
    {
        _factory = factory;
        _generator = generator;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PayRunListItem>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var runs = await db.PayRuns.AsNoTracking()
            .Include(r => r.Payslips)
            .OrderByDescending(r => r.PeriodStart)
            .ToListAsync(ct);

        return runs.Select(r => new PayRunListItem(
                r.Id,
                r.PeriodStart,
                r.PeriodEnd,
                r.PayDate,
                r.Status,
                r.Payslips.Count,
                r.Payslips.Sum(p => p.Gross),
                r.Payslips.Sum(p => p.Net)))
            .ToList();
    }

    public async Task<PayRun?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var run = await db.PayRuns.AsNoTracking()
            .Include(r => r.Payslips).ThenInclude(p => p.Employee).ThenInclude(e => e!.Department)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (run is not null)
        {
            run.Payslips = run.Payslips.OrderBy(p => p.Employee!.LastName).ThenBy(p => p.Employee!.FirstName).ToList();
        }

        return run;
    }

    public async Task<Payslip?> GetPayslipAsync(int payslipId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var payslip = await db.Payslips.AsNoTracking()
            .Include(p => p.PayRun)
            .Include(p => p.Employee).ThenInclude(e => e!.Department)
            .FirstOrDefaultAsync(p => p.Id == payslipId, ct);

        if (payslip is null)
        {
            return null;
        }

        // Employees may only open their own payslips.
        if (_user.Role == UserRole.Employee && _user.EmployeeId != payslip.EmployeeId)
        {
            throw new DomainException("You do not have access to this payslip.");
        }

        return payslip;
    }

    public async Task<PayRun> CreateAsync(int year, int month, CancellationToken ct = default)
    {
        EnsureAdmin();

        if (month is < 1 or > 12 || year < 2000)
        {
            throw new DomainException("Please choose a valid period.");
        }

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        await using var db = await _factory.CreateDbContextAsync(ct);

        if (await db.PayRuns.AnyAsync(r => r.PeriodStart == start, ct))
        {
            throw new DomainException($"A pay run for {start:MMMM yyyy} already exists.");
        }

        var payDay = (await db.PayrollSettings.AsNoTracking().FirstOrDefaultAsync(ct))?.PayDay ?? 28;
        var run = new PayRun
        {
            PeriodStart = start,
            PeriodEnd = end,
            PayDate = new DateTime(year, month, Math.Min(payDay, DateTime.DaysInMonth(year, month))),
            Status = PayRunStatus.Draft,
            CreatedAt = _clock.Now,
            CreatedBy = _user.AuditName()
        };

        db.PayRuns.Add(run);
        await db.SaveChangesAsync(ct);

        db.Audit(_user, _clock, "Create", nameof(PayRun), run.Id, run.PeriodLabel);
        await db.SaveChangesAsync(ct);

        return run;
    }

    public async Task CalculateAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var run = await db.PayRuns.Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Id == id, ct)
                  ?? throw new DomainException("Pay run not found.");

        if (run.IsLocked)
        {
            throw new DomainException("This pay run has been paid and is locked.");
        }

        if (run.Status == PayRunStatus.Approved)
        {
            throw new DomainException("An approved pay run cannot be recalculated.");
        }

        db.Payslips.RemoveRange(run.Payslips);
        var payslips = await _generator.GenerateAsync(db, run, ct);
        db.Payslips.AddRange(payslips);

        run.Status = PayRunStatus.Calculated;
        run.CalculatedAt = _clock.Now;

        db.Audit(_user, _clock, "Calculate", nameof(PayRun), run.Id,
            $"{run.PeriodLabel}: {payslips.Count} payslips, gross {payslips.Sum(p => p.Gross):N2}");
        await db.SaveChangesAsync(ct);
    }

    public async Task ApproveAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var run = await db.PayRuns.Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Id == id, ct)
                  ?? throw new DomainException("Pay run not found.");

        if (run.Status != PayRunStatus.Calculated)
        {
            throw new DomainException("Only calculated pay runs can be approved.");
        }

        if (run.Payslips.Count == 0)
        {
            throw new DomainException("The pay run has no payslips.");
        }

        run.Status = PayRunStatus.Approved;
        run.ApprovedAt = _clock.Now;
        run.ApprovedBy = _user.AuditName();

        db.Audit(_user, _clock, "Approve", nameof(PayRun), run.Id, run.PeriodLabel);
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkPaidAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var run = await db.PayRuns.FirstOrDefaultAsync(r => r.Id == id, ct)
                  ?? throw new DomainException("Pay run not found.");

        if (run.IsLocked)
        {
            throw new DomainException("This pay run is already paid.");
        }

        if (run.Status == PayRunStatus.Draft)
        {
            throw new DomainException("Calculate the pay run before marking it as paid.");
        }

        run.Status = PayRunStatus.Paid;
        run.PaidAt = _clock.Now;

        db.Audit(_user, _clock, "MarkPaid", nameof(PayRun), run.Id, run.PeriodLabel);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var run = await db.PayRuns.FirstOrDefaultAsync(r => r.Id == id, ct)
                  ?? throw new DomainException("Pay run not found.");

        if (run.Status is PayRunStatus.Approved or PayRunStatus.Paid)
        {
            throw new DomainException("Approved or paid pay runs cannot be deleted.");
        }

        db.PayRuns.Remove(run);
        db.Audit(_user, _clock, "Delete", nameof(PayRun), id, run.PeriodLabel);
        await db.SaveChangesAsync(ct);
    }

    private void EnsureAdmin()
    {
        if (!_user.IsAdmin())
        {
            throw new DomainException("Only administrators can manage pay runs.");
        }
    }
}
