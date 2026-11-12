using Payroll.Core.Calculation;
using Payroll.Core.Domain;

namespace Payroll.Tests.Calculation;

public class PayrollCalculatorTests
{
    private readonly PayrollCalculator _sut = new();

    [Fact]
    public void Salaried_employee_with_pension_and_insurance()
    {
        var input = new PayrollInput
        {
            PayType = PayType.Salaried,
            AnnualSalary = 60_000m,
            PensionOptIn = true,
            OtherDeductions = 120m
        };

        var result = _sut.Calculate(input, PayrollRules.Default);

        Assert.Equal(5000m, result.Gross);
        Assert.Equal(700m, result.IncomeTax);
        Assert.Equal(250m, result.SocialContribution);
        Assert.Equal(150m, result.Pension);
        Assert.Equal(120m, result.OtherDeductions);
        Assert.Equal(3780m, result.Net);
    }

    [Fact]
    public void Hourly_employee_gets_time_and_a_half_for_overtime()
    {
        var input = new PayrollInput
        {
            PayType = PayType.Hourly,
            HourlyRate = 20m,
            WeeklyHours = new[] { 40m, 45m, 38m, 42m }
        };

        var result = _sut.Calculate(input, PayrollRules.Default);

        Assert.Equal(158m, result.RegularHours);
        Assert.Equal(7m, result.OvertimeHours);
        Assert.Equal(3370m, result.Gross);
        Assert.Equal(355.50m, result.IncomeTax);
        Assert.Equal(168.50m, result.SocialContribution);
        Assert.Equal(0m, result.Pension);
        Assert.Equal(2846m, result.Net);
    }

    [Fact]
    public void Low_earner_pays_no_income_tax()
    {
        var input = new PayrollInput { PayType = PayType.Salaried, AnnualSalary = 9_600m };

        var result = _sut.Calculate(input, PayrollRules.Default);

        Assert.Equal(800m, result.Gross);
        Assert.Equal(0m, result.IncomeTax);
        Assert.Equal(40m, result.SocialContribution);
        Assert.Equal(760m, result.Net);
    }

    [Fact]
    public void Net_equals_gross_minus_all_deductions()
    {
        var input = new PayrollInput
        {
            PayType = PayType.Salaried,
            AnnualSalary = 88_000m,
            PensionOptIn = true,
            OtherDeductions = 145m
        };

        var result = _sut.Calculate(input, PayrollRules.Default);

        Assert.Equal(result.Gross - result.TotalDeductions, result.Net);
    }

    [Fact]
    public void Hourly_employee_without_timesheets_earns_nothing()
    {
        var input = new PayrollInput { PayType = PayType.Hourly, HourlyRate = 30m };

        var result = _sut.Calculate(input, PayrollRules.Default);

        Assert.Equal(0m, result.Gross);
        Assert.Equal(0m, result.Net);
    }
}
