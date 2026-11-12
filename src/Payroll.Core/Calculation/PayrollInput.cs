using Payroll.Core.Domain;

namespace Payroll.Core.Calculation;

public sealed class PayrollInput
{
    public PayType PayType { get; init; }

    public decimal AnnualSalary { get; init; }

    public decimal HourlyRate { get; init; }

    /// <summary>Total hours per approved week in the period (hourly employees only).</summary>
    public IReadOnlyList<decimal> WeeklyHours { get; init; } = Array.Empty<decimal>();

    public bool PensionOptIn { get; init; }

    /// <summary>Sum of fixed monthly deductions (health insurance etc.).</summary>
    public decimal OtherDeductions { get; init; }

    public static PayrollInput ForEmployee(Employee employee, IEnumerable<decimal> weeklyHours)
    {
        return new PayrollInput
        {
            PayType = employee.PayType,
            AnnualSalary = employee.AnnualSalary ?? 0m,
            HourlyRate = employee.HourlyRate ?? 0m,
            WeeklyHours = weeklyHours.ToList(),
            PensionOptIn = employee.PensionOptIn,
            OtherDeductions = employee.Deductions.Sum(d => d.Amount)
        };
    }
}
