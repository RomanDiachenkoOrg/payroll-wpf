namespace Payroll.Core.Calculation;

public sealed record PayslipBreakdown(
    decimal RegularHours,
    decimal OvertimeHours,
    decimal Gross,
    decimal IncomeTax,
    decimal SocialContribution,
    decimal Pension,
    decimal OtherDeductions,
    decimal Net)
{
    public decimal TotalDeductions => IncomeTax + SocialContribution + Pension + OtherDeductions;
}
