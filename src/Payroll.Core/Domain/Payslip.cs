namespace Payroll.Core.Domain;

public class Payslip
{
    public int Id { get; set; }

    public int PayRunId { get; set; }

    public PayRun? PayRun { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public PayType PayType { get; set; }

    public decimal RegularHours { get; set; }

    public decimal OvertimeHours { get; set; }

    public decimal Gross { get; set; }

    public decimal IncomeTax { get; set; }

    public decimal SocialContribution { get; set; }

    public decimal Pension { get; set; }

    public decimal OtherDeductions { get; set; }

    public decimal Net { get; set; }

    public decimal TotalDeductions => IncomeTax + SocialContribution + Pension + OtherDeductions;
}
