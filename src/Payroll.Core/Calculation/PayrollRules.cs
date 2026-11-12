using Payroll.Core.Domain;

namespace Payroll.Core.Calculation;

public sealed record TaxBracketRule(decimal LowerBound, decimal? UpperBound, decimal Rate);

/// <summary>
/// Immutable snapshot of the rules used by <see cref="PayrollCalculator"/>.
/// </summary>
public sealed class PayrollRules
{
    public PayrollRules(
        IEnumerable<TaxBracketRule> brackets,
        decimal socialContributionRate,
        decimal pensionRate,
        decimal overtimeMultiplier,
        decimal weeklyOvertimeThreshold)
    {
        Brackets = brackets.OrderBy(b => b.LowerBound).ToList();
        if (Brackets.Count == 0)
        {
            throw new ArgumentException("At least one tax bracket is required.", nameof(brackets));
        }

        SocialContributionRate = socialContributionRate;
        PensionRate = pensionRate;
        OvertimeMultiplier = overtimeMultiplier;
        WeeklyOvertimeThreshold = weeklyOvertimeThreshold;
    }

    public IReadOnlyList<TaxBracketRule> Brackets { get; }

    public decimal SocialContributionRate { get; }

    public decimal PensionRate { get; }

    public decimal OvertimeMultiplier { get; }

    public decimal WeeklyOvertimeThreshold { get; }

    public static PayrollRules Default { get; } = new(
        new[]
        {
            new TaxBracketRule(0m, 1000m, 0m),
            new TaxBracketRule(1000m, 4000m, 0.15m),
            new TaxBracketRule(4000m, null, 0.25m)
        },
        socialContributionRate: 0.05m,
        pensionRate: 0.03m,
        overtimeMultiplier: 1.5m,
        weeklyOvertimeThreshold: 40m);

    public static PayrollRules From(IEnumerable<TaxBracket> brackets, PayrollSetting setting) =>
        new(
            brackets.Select(b => new TaxBracketRule(b.LowerBound, b.UpperBound, b.Rate)),
            setting.SocialContributionRate,
            setting.PensionRate,
            setting.OvertimeMultiplier,
            setting.WeeklyOvertimeThreshold);
}
