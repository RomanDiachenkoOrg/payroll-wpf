using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IDashboardService
{
    Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default);
}

public sealed class DashboardService : IDashboardService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public DashboardService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var headcount = await db.Employees.CountAsync(e => e.Status == EmployeeStatus.Active, ct);
        var inactive = await db.Employees.CountAsync(e => e.Status == EmployeeStatus.Inactive, ct);

        var pendingQuery = db.Timesheets.Where(t => t.Status == TimesheetStatus.Submitted);
        if (_user.IsManager() && _user.DepartmentId is { } departmentId)
        {
            pendingQuery = pendingQuery.Where(t => t.Employee!.DepartmentId == departmentId);
        }

        var pending = await pendingQuery.CountAsync(ct);

        var lastPaid = await db.PayRuns.AsNoTracking()
            .Include(r => r.Payslips).ThenInclude(p => p.Employee).ThenInclude(e => e!.Department)
            .Where(r => r.Status == PayRunStatus.Paid)
            .OrderByDescending(r => r.PeriodStart)
            .FirstOrDefaultAsync(ct);

        var bars = lastPaid?.Payslips
                       .GroupBy(p => p.Employee!.Department!.Name)
                       .Select(g => new ChartBar(g.Key, g.Sum(p => p.Gross)))
                       .OrderByDescending(b => b.Value)
                       .ToList()
                   ?? new List<ChartBar>();

        var today = _clock.Today;
        var upcoming = await db.PayRuns.AsNoTracking()
            .Where(r => r.Status != PayRunStatus.Paid && r.PayDate >= today)
            .OrderBy(r => r.PayDate)
            .Select(r => (DateTime?)r.PayDate)
            .FirstOrDefaultAsync(ct);

        var payDay = (await db.PayrollSettings.AsNoTracking().FirstOrDefaultAsync(ct))?.PayDay ?? 28;

        return new DashboardSummary(
            headcount,
            inactive,
            lastPaid?.Payslips.Sum(p => p.Gross) ?? 0m,
            lastPaid?.Payslips.Sum(p => p.Net) ?? 0m,
            lastPaid?.PeriodLabel,
            pending,
            upcoming ?? NextPayDate(today, payDay),
            bars);
    }

    public static DateTime NextPayDate(DateTime today, int payDay)
    {
        var candidate = new DateTime(today.Year, today.Month, Math.Min(payDay, DateTime.DaysInMonth(today.Year, today.Month)));
        if (candidate >= today)
        {
            return candidate;
        }

        var next = today.AddMonths(1);
        return new DateTime(next.Year, next.Month, Math.Min(payDay, DateTime.DaysInMonth(next.Year, next.Month)));
    }
}
