using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeListItem>> SearchAsync(EmployeeQuery query, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeLookup>> GetActiveLookupAsync(int? departmentId = null, CancellationToken ct = default);

    Task<Employee?> GetAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Payslip>> GetPayslipsAsync(int employeeId, CancellationToken ct = default);

    Task<bool> IsEmailInUseAsync(string email, int? excludeEmployeeId = null, CancellationToken ct = default);

    Task<Employee> CreateAsync(EmployeeEditModel model, CancellationToken ct = default);

    Task UpdateAsync(int id, EmployeeEditModel model, CancellationToken ct = default);

    Task DeactivateAsync(int id, CancellationToken ct = default);

    Task ReactivateAsync(int id, CancellationToken ct = default);

    Task AddRaiseAsync(int id, DateTime effectiveDate, decimal newAmount, string reason, CancellationToken ct = default);
}

public sealed class EmployeeService : IEmployeeService
{
    private const decimal StandardHoursPerYear = 2080m;

    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public EmployeeService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<PagedResult<EmployeeListItem>> SearchAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var q = db.Employees.AsNoTracking().Include(e => e.Department).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(e => EF.Functions.Like(e.FirstName, pattern)
                             || EF.Functions.Like(e.LastName, pattern)
                             || EF.Functions.Like(e.FirstName + " " + e.LastName, pattern)
                             || EF.Functions.Like(e.Email, pattern)
                             || EF.Functions.Like(e.EmployeeNumber, pattern));
        }

        if (query.DepartmentId is { } departmentId)
        {
            q = q.Where(e => e.DepartmentId == departmentId);
        }

        if (query.Status is { } status)
        {
            q = q.Where(e => e.Status == status);
        }

        // SQLite cannot order by decimal columns, and the list is small, so sorting
        // and paging happen in memory after filtering.
        var rows = (await q.ToListAsync(ct)).Select(ToListItem);
        var sorted = Sort(rows, query.SortBy, query.Descending).ToList();

        var pageSize = Math.Max(1, query.PageSize);
        var page = Math.Max(1, query.Page);
        var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<EmployeeListItem>(items, sorted.Count, page, pageSize);
    }

    public async Task<IReadOnlyList<EmployeeLookup>> GetActiveLookupAsync(int? departmentId = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var q = db.Employees.AsNoTracking().Where(e => e.Status == EmployeeStatus.Active);
        if (departmentId is { } id)
        {
            q = q.Where(e => e.DepartmentId == id);
        }

        return await q.OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Select(e => new EmployeeLookup(e.Id, e.FirstName + " " + e.LastName, e.DepartmentId))
            .ToListAsync(ct);
    }

    public async Task<Employee?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Employees.AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.SalaryHistory)
            .Include(e => e.Deductions).ThenInclude(d => d.DeductionType)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<IReadOnlyList<Payslip>> GetPayslipsAsync(int employeeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var payslips = await db.Payslips.AsNoTracking()
            .Include(p => p.PayRun)
            .Where(p => p.EmployeeId == employeeId && p.PayRun!.Status != PayRunStatus.Draft)
            .ToListAsync(ct);

        return payslips.OrderByDescending(p => p.PayRun!.PeriodStart).ToList();
    }

    public async Task<bool> IsEmailInUseAsync(string email, int? excludeEmployeeId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var normalized = EmailAddress.Normalize(email);
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Employees.AnyAsync(
            e => e.Email == normalized && (excludeEmployeeId == null || e.Id != excludeEmployeeId),
            ct);
    }

    public async Task<Employee> CreateAsync(EmployeeEditModel model, CancellationToken ct = default)
    {
        EnsureAdmin();
        Validate(model);

        await using var db = await _factory.CreateDbContextAsync(ct);
        await EnsureEmailUnique(db, model.Email, null, ct);
        await EnsureDepartmentExists(db, model.DepartmentId, ct);

        var employee = new Employee { EmployeeNumber = await NextEmployeeNumber(db, ct) };
        Apply(employee, model);

        employee.SalaryHistory.Add(new SalaryHistory
        {
            EffectiveDate = employee.HireDate,
            AnnualSalary = employee.AnnualSalary,
            HourlyRate = employee.HourlyRate,
            Reason = "Hire",
            ChangedBy = _user.AuditName()
        });

        db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);

        db.Audit(_user, _clock, "Create", nameof(Employee), employee.Id, $"{employee.EmployeeNumber} {employee.FullName}");
        await db.SaveChangesAsync(ct);

        return employee;
    }

    public async Task UpdateAsync(int id, EmployeeEditModel model, CancellationToken ct = default)
    {
        EnsureAdmin();
        Validate(model);

        await using var db = await _factory.CreateDbContextAsync(ct);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
                       ?? throw new DomainException("Employee not found.");

        await EnsureEmailUnique(db, model.Email, id, ct);
        await EnsureDepartmentExists(db, model.DepartmentId, ct);

        var payChanged = employee.PayType != model.PayType
                         || employee.AnnualSalary != model.AnnualSalary
                         || employee.HourlyRate != model.HourlyRate;

        Apply(employee, model);

        if (payChanged)
        {
            db.SalaryHistory.Add(new SalaryHistory
            {
                EmployeeId = employee.Id,
                EffectiveDate = _clock.Today,
                AnnualSalary = employee.AnnualSalary,
                HourlyRate = employee.HourlyRate,
                Reason = "Pay details updated",
                ChangedBy = _user.AuditName()
            });
        }

        db.Audit(_user, _clock, "Update", nameof(Employee), employee.Id, employee.FullName);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
                       ?? throw new DomainException("Employee not found.");

        if (employee.Status == EmployeeStatus.Inactive)
        {
            throw new DomainException($"{employee.FullName} is already inactive.");
        }

        employee.Status = EmployeeStatus.Inactive;
        employee.TerminationDate = _clock.Today;

        db.Audit(_user, _clock, "Deactivate", nameof(Employee), employee.Id, employee.FullName);
        await db.SaveChangesAsync(ct);
    }

    public async Task ReactivateAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
                       ?? throw new DomainException("Employee not found.");

        employee.Status = EmployeeStatus.Active;
        employee.TerminationDate = null;

        db.Audit(_user, _clock, "Reactivate", nameof(Employee), employee.Id, employee.FullName);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddRaiseAsync(int id, DateTime effectiveDate, decimal newAmount, string reason, CancellationToken ct = default)
    {
        EnsureAdmin();

        if (newAmount <= 0)
        {
            throw new DomainException("New amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Reason is required.");
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
                       ?? throw new DomainException("Employee not found.");

        if (effectiveDate.Date < employee.HireDate.Date)
        {
            throw new DomainException("Effective date cannot be before the hire date.");
        }

        var history = new SalaryHistory
        {
            EmployeeId = employee.Id,
            EffectiveDate = effectiveDate.Date,
            Reason = reason.Trim(),
            ChangedBy = _user.AuditName()
        };

        string details;
        if (employee.PayType == PayType.Salaried)
        {
            details = $"Annual salary {employee.AnnualSalary:N2} -> {newAmount:N2}";
            employee.AnnualSalary = newAmount;
            history.AnnualSalary = newAmount;
        }
        else
        {
            details = $"Hourly rate {employee.HourlyRate:N2} -> {newAmount:N2}";
            employee.HourlyRate = newAmount;
            history.HourlyRate = newAmount;
        }

        db.SalaryHistory.Add(history);
        db.Audit(_user, _clock, "Raise", nameof(Employee), employee.Id, details);
        await db.SaveChangesAsync(ct);
    }

    private void Validate(EmployeeEditModel model)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(model.FirstName))
        {
            errors.Add("First name is required.");
        }

        if (string.IsNullOrWhiteSpace(model.LastName))
        {
            errors.Add("Last name is required.");
        }

        if (!EmailAddress.IsValid(model.Email))
        {
            errors.Add("A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(model.JobTitle))
        {
            errors.Add("Job title is required.");
        }

        if (model.HireDate.Date > _clock.Today)
        {
            errors.Add("Hire date cannot be in the future.");
        }

        if (model.PayType == PayType.Salaried && (model.AnnualSalary is null || model.AnnualSalary <= 0))
        {
            errors.Add("Annual salary must be greater than zero.");
        }

        if (model.PayType == PayType.Hourly && (model.HourlyRate is null || model.HourlyRate <= 0))
        {
            errors.Add("Hourly rate must be greater than zero.");
        }

        if (errors.Count > 0)
        {
            throw new DomainException(string.Join(Environment.NewLine, errors));
        }
    }

    private static void Apply(Employee employee, EmployeeEditModel model)
    {
        employee.FirstName = model.FirstName.Trim();
        employee.LastName = model.LastName.Trim();
        employee.Email = EmailAddress.Normalize(model.Email);
        employee.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        employee.JobTitle = model.JobTitle.Trim();
        employee.DepartmentId = model.DepartmentId;
        employee.HireDate = model.HireDate.Date;
        employee.PayType = model.PayType;
        employee.AnnualSalary = model.PayType == PayType.Salaried ? model.AnnualSalary : null;
        employee.HourlyRate = model.PayType == PayType.Hourly ? model.HourlyRate : null;
        employee.PensionOptIn = model.PensionOptIn;
    }

    private static async Task EnsureEmailUnique(PayrollDbContext db, string email, int? excludeId, CancellationToken ct)
    {
        var normalized = EmailAddress.Normalize(email);
        var exists = await db.Employees.AnyAsync(e => e.Email == normalized && (excludeId == null || e.Id != excludeId), ct);
        if (exists)
        {
            throw new DomainException($"Another employee already uses {normalized}.");
        }
    }

    private static async Task EnsureDepartmentExists(PayrollDbContext db, int departmentId, CancellationToken ct)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == departmentId, ct))
        {
            throw new DomainException("Please select a department.");
        }
    }

    private static async Task<string> NextEmployeeNumber(PayrollDbContext db, CancellationToken ct)
    {
        var numbers = await db.Employees.Select(e => e.EmployeeNumber).ToListAsync(ct);
        var max = numbers
            .Select(n => int.TryParse(n.AsSpan(1), out var value) ? value : 0)
            .DefaultIfEmpty(1000)
            .Max();
        return $"E{max + 1:D4}";
    }

    private void EnsureAdmin()
    {
        if (!_user.IsAdmin())
        {
            throw new DomainException("Only administrators can change employee records.");
        }
    }

    private static EmployeeListItem ToListItem(Employee e) => new(
        e.Id,
        e.EmployeeNumber,
        e.FullName,
        e.Email,
        e.DepartmentId,
        e.Department?.Name ?? string.Empty,
        e.JobTitle,
        e.PayType,
        e.AnnualSalary,
        e.HourlyRate,
        e.HireDate,
        e.Status);

    private static IEnumerable<EmployeeListItem> Sort(IEnumerable<EmployeeListItem> rows, string sortBy, bool descending)
    {
        Func<EmployeeListItem, object> key = sortBy switch
        {
            EmployeeSortFields.Number => r => r.EmployeeNumber,
            EmployeeSortFields.Email => r => r.Email,
            EmployeeSortFields.Department => r => r.DepartmentName,
            EmployeeSortFields.JobTitle => r => r.JobTitle,
            EmployeeSortFields.HireDate => r => r.HireDate,
            EmployeeSortFields.Rate => r => r.AnnualSalary ?? (r.HourlyRate ?? 0m) * StandardHoursPerYear,
            EmployeeSortFields.Status => r => r.Status,
            _ => r => r.FullName
        };

        var ordered = descending
            ? rows.OrderByDescending(key).ThenBy(r => r.EmployeeNumber)
            : rows.OrderBy(key).ThenBy(r => r.EmployeeNumber);

        return ordered;
    }
}
