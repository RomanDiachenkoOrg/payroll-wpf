using Payroll.Core.Calculation;

namespace Payroll.Tests.Calculation;

public class OvertimeCalculatorTests
{
    private readonly OvertimeCalculator _sut = new(40m);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(38, 38, 0)]
    [InlineData(40, 40, 0)]
    [InlineData(45, 40, 5)]
    [InlineData(52.5, 40, 12.5)]
    public void Splits_a_single_week(decimal hours, decimal regular, decimal overtime)
    {
        var split = _sut.SplitWeek(hours);

        Assert.Equal(regular, split.Regular);
        Assert.Equal(overtime, split.Overtime);
    }

    [Fact]
    public void Overtime_is_counted_per_week_not_per_month()
    {
        // 160 hours in total, but two weeks are over the threshold.
        var split = _sut.SplitWeeks(new[] { 45m, 35m, 42m, 38m });

        Assert.Equal(153m, split.Regular);
        Assert.Equal(7m, split.Overtime);
    }

    [Fact]
    public void Negative_hours_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.SplitWeek(-1m));
    }
}
