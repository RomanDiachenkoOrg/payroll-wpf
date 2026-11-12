using Payroll.Core.Domain;

namespace Payroll.Core.Calculation;

public interface IPayrollCalculator
{
    PayslipBreakdown Calculate(PayrollInput input, PayrollRules rules);
}

/// <summary>
/// Monthly payroll calculation.
/// <list type="bullet">
///   <item>Salaried: gross = annual salary / 12.</item>
///   <item>Hourly: gross = rate * regular + rate * multiplier * overtime.</item>
///   <item>Deductions: progressive income tax, social contribution, optional pension, fixed deductions.</item>
/// </list>
/// </summary>
public sealed class PayrollCalculator : IPayrollCalculator
{
    public PayslipBreakdown Calculate(PayrollInput input, PayrollRules rules)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(rules);

        decimal gross;
        HoursSplit hours = default;

        switch (input.PayType)
        {
            case PayType.Salaried:
                if (input.AnnualSalary < 0)
                {
                    throw new ArgumentException("Annual salary cannot be negative.", nameof(input));
                }

                gross = input.AnnualSalary / 12m;
                break;

            case PayType.Hourly:
                if (input.HourlyRate < 0)
                {
                    throw new ArgumentException("Hourly rate cannot be negative.", nameof(input));
                }

                hours = new OvertimeCalculator(rules.WeeklyOvertimeThreshold).SplitWeeks(input.WeeklyHours);
                gross = input.HourlyRate * hours.Regular
                        + input.HourlyRate * rules.OvertimeMultiplier * hours.Overtime;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(input), input.PayType, "Unknown pay type.");
        }

        gross = Money.Round(gross);

        var tax = new TaxCalculator(rules.Brackets).Calculate(gross);
        var social = Money.Round(gross * rules.SocialContributionRate);
        var pension = input.PensionOptIn ? Money.Round(gross * rules.PensionRate) : 0m;
        var other = Money.Round(input.OtherDeductions);
        var net = gross - tax - social - pension - other;

        return new PayslipBreakdown(
            hours.Regular,
            hours.Overtime,
            gross,
            tax,
            social,
            pension,
            other,
            net);
    }
}
