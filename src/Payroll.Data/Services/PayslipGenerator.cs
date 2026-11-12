using Microsoft.EntityFrameworkCore;
using Payroll.Core.Calculation;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

/// <summary>
/// Builds payslips for a pay run from employees, approved timesheets and the current rules.
/// </summary>
public sealed class PayslipGenerator
{
    private readonly IPayrollCalculator _calculator;

    public PayslipGenerator(IPayrollCalculator calculator)
    {
        _calculator = calculator;
    }

    public async Task<List<Payslip>> GenerateAsync(PayrollDbContext db, PayRun run, CancellationToken ct = default)
    {
        var rules = await PayrollRulesLoader.LoadAsync(db, ct);

        var employees = await db.Employees
            .Include(e => e.Deductions)
            .Where(e => e.Status == EmployeeStatus.Active && e.HireDate <= run.PeriodEnd)
            .ToListAsync(ct);

        var sheets = await db.Timesheets
            .Include(t => t.Entries)
            .Where(t => t.Status == TimesheetStatus.Approved
                        && t.WeekStart >= run.PeriodStart
                        && t.WeekStart <= run.PeriodEnd)
            .ToListAsync(ct);

        var hoursByEmployee = sheets
            .GroupBy(t => t.EmployeeId)
            .ToDictionary(g => g.Key, g => g.Select(t => t.TotalHours).ToList());

        var payslips = new List<Payslip>();
        foreach (var employee in employees.OrderBy(e => e.EmployeeNumber))
        {
            var weeks = hoursByEmployee.TryGetValue(employee.Id, out var list) ? list : new List<decimal>();
            if (employee.PayType == PayType.Hourly && weeks.Count == 0)
            {
                continue;
            }

            var breakdown = _calculator.Calculate(PayrollInput.ForEmployee(employee, weeks), rules);
            payslips.Add(new Payslip
            {
                PayRunId = run.Id,
                EmployeeId = employee.Id,
                PayType = employee.PayType,
                RegularHours = breakdown.RegularHours,
                OvertimeHours = breakdown.OvertimeHours,
                Gross = breakdown.Gross,
                IncomeTax = breakdown.IncomeTax,
                SocialContribution = breakdown.SocialContribution,
                Pension = breakdown.Pension,
                OtherDeductions = breakdown.OtherDeductions,
                Net = breakdown.Net
            });
        }

        return payslips;
    }
}

internal static class PayrollRulesLoader
{
    public static async Task<PayrollRules> LoadAsync(PayrollDbContext db, CancellationToken ct)
    {
        var brackets = await db.TaxBrackets.AsNoTracking().OrderBy(b => b.SortOrder).ToListAsync(ct);
        var setting = await db.PayrollSettings.AsNoTracking().FirstOrDefaultAsync(ct);

        if (brackets.Count == 0 || setting is null)
        {
            return PayrollRules.Default;
        }

        return PayrollRules.From(brackets, setting);
    }
}
