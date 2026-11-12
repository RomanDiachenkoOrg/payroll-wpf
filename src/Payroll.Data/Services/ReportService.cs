using Microsoft.EntityFrameworkCore;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IReportService
{
    /// <summary>
    /// Payroll cost per department for pay runs whose period starts within [from, to].
    /// Draft pay runs are excluded.
    /// </summary>
    Task<IReadOnlyList<DepartmentCostRow>> GetCostByDepartmentAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

public sealed class ReportService : IReportService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;

    public ReportService(IDbContextFactory<PayrollDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<DepartmentCostRow>> GetCostByDepartmentAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var start = from.Date;
        var end = to.Date;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var payslips = await db.Payslips.AsNoTracking()
            .Include(p => p.Employee).ThenInclude(e => e!.Department)
            .Where(p => p.PayRun!.Status != PayRunStatus.Draft
                        && p.PayRun.PeriodStart >= start
                        && p.PayRun.PeriodStart <= end)
            .ToListAsync(ct);

        return payslips
            .GroupBy(p => p.Employee!.Department!.Name)
            .Select(g => new DepartmentCostRow(
                g.Key,
                g.Select(p => p.EmployeeId).Distinct().Count(),
                g.Sum(p => p.Gross),
                g.Sum(p => p.IncomeTax),
                g.Sum(p => p.SocialContribution),
                g.Sum(p => p.Pension),
                g.Sum(p => p.OtherDeductions),
                g.Sum(p => p.Net)))
            .OrderBy(r => r.Department)
            .ToList();
    }
}
