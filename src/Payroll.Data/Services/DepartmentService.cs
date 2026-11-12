using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentSummary>> GetAllAsync(CancellationToken ct = default);

    Task<DepartmentSummary> CreateAsync(string name, string code, string? costCenter, CancellationToken ct = default);

    Task UpdateAsync(int id, string name, string code, string? costCenter, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}

public sealed class DepartmentService : IDepartmentService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public DepartmentService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<DepartmentSummary>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentSummary(
                d.Id,
                d.Name,
                d.Code,
                d.CostCenter,
                d.Employees.Count(e => e.Status == EmployeeStatus.Active),
                d.Employees.Count))
            .ToListAsync(ct);
    }

    public async Task<DepartmentSummary> CreateAsync(string name, string code, string? costCenter, CancellationToken ct = default)
    {
        EnsureAdmin();
        (name, code) = Normalize(name, code);

        await using var db = await _factory.CreateDbContextAsync(ct);
        await EnsureUnique(db, name, code, null, ct);

        var department = new Department { Name = name, Code = code, CostCenter = NullIfEmpty(costCenter) };
        db.Departments.Add(department);
        await db.SaveChangesAsync(ct);

        db.Audit(_user, _clock, "Create", nameof(Department), department.Id, department.Name);
        await db.SaveChangesAsync(ct);

        return new DepartmentSummary(department.Id, department.Name, department.Code, department.CostCenter, 0, 0);
    }

    public async Task UpdateAsync(int id, string name, string code, string? costCenter, CancellationToken ct = default)
    {
        EnsureAdmin();
        (name, code) = Normalize(name, code);

        await using var db = await _factory.CreateDbContextAsync(ct);
        var department = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
                         ?? throw new DomainException("Department not found.");

        await EnsureUnique(db, name, code, id, ct);

        department.Name = name;
        department.Code = code;
        department.CostCenter = NullIfEmpty(costCenter);

        db.Audit(_user, _clock, "Update", nameof(Department), department.Id, department.Name);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        EnsureAdmin();

        await using var db = await _factory.CreateDbContextAsync(ct);
        var department = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
                         ?? throw new DomainException("Department not found.");

        var active = await db.Employees.CountAsync(e => e.DepartmentId == id && e.Status == EmployeeStatus.Active, ct);
        if (active > 0)
        {
            throw new DomainException(
                $"Cannot delete {department.Name}: it has {active} active employee(s). Move or deactivate them first.");
        }

        if (await db.Employees.AnyAsync(e => e.DepartmentId == id, ct))
        {
            throw new DomainException(
                $"Cannot delete {department.Name}: former employees are still linked to it for payroll history.");
        }

        db.Departments.Remove(department);
        db.Audit(_user, _clock, "Delete", nameof(Department), id, department.Name);
        await db.SaveChangesAsync(ct);
    }

    private static (string Name, string Code) Normalize(string name, string code)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Department name is required.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Department code is required.");
        }

        code = code.Trim().ToUpperInvariant();
        if (code.Length > 10)
        {
            throw new DomainException("Department code must be at most 10 characters.");
        }

        return (name.Trim(), code);
    }

    private static async Task EnsureUnique(PayrollDbContext db, string name, string code, int? excludeId, CancellationToken ct)
    {
        var others = await db.Departments
            .Where(d => excludeId == null || d.Id != excludeId)
            .Select(d => new { d.Name, d.Code })
            .ToListAsync(ct);

        if (others.Any(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"A department named '{name}' already exists.");
        }

        if (others.Any(d => string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Department code '{code}' is already used.");
        }
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void EnsureAdmin()
    {
        if (!_user.IsAdmin())
        {
            throw new DomainException("Only administrators can manage departments.");
        }
    }
}
