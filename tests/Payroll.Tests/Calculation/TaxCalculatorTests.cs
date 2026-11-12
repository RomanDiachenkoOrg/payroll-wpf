using Payroll.Core.Calculation;

namespace Payroll.Tests.Calculation;

public class TaxCalculatorTests
{
    private readonly TaxCalculator _sut = new(PayrollRules.Default.Brackets);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(800, 0)]
    [InlineData(1000, 0)]
    [InlineData(2500, 225)]
    [InlineData(4000, 450)]
    [InlineData(5000, 700)]
    [InlineData(10000, 1950)]
    public void Calculates_progressive_tax(decimal gross, decimal expected)
    {
        Assert.Equal(expected, _sut.Calculate(gross));
    }

    [Fact]
    public void Negative_gross_is_not_taxed()
    {
        Assert.Equal(0m, _sut.Calculate(-50m));
    }
}
