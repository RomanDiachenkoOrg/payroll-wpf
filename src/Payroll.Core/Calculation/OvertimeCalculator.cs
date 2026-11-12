namespace Payroll.Core.Calculation;

public readonly record struct HoursSplit(decimal Regular, decimal Overtime)
{
    public decimal Total => Regular + Overtime;
}

/// <summary>
/// Splits worked hours into regular and overtime. Overtime is counted per week:
/// every hour above the weekly threshold is overtime.
/// </summary>
public sealed class OvertimeCalculator
{
    private readonly decimal _weeklyThreshold;

    public OvertimeCalculator(decimal weeklyThreshold)
    {
        if (weeklyThreshold <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weeklyThreshold));
        }

        _weeklyThreshold = weeklyThreshold;
    }

    public HoursSplit SplitWeek(decimal weeklyHours)
    {
        if (weeklyHours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weeklyHours), "Hours cannot be negative.");
        }

        if (weeklyHours > _weeklyThreshold)
        {
            return new HoursSplit(_weeklyThreshold, weeklyHours - _weeklyThreshold);
        }

        return new HoursSplit(weeklyHours, 0m);
    }

    public HoursSplit SplitWeeks(IEnumerable<decimal> weeklyHours)
    {
        decimal regular = 0m, overtime = 0m;
        foreach (var week in weeklyHours)
        {
            var split = SplitWeek(week);
            regular += split.Regular;
            overtime += split.Overtime;
        }

        return new HoursSplit(regular, overtime);
    }
}
