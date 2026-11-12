namespace Payroll.Core.Domain;

public class EmployeeDeduction
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int DeductionTypeId { get; set; }

    public DeductionType? DeductionType { get; set; }

    /// <summary>Fixed monthly amount.</summary>
    public decimal Amount { get; set; }
}
