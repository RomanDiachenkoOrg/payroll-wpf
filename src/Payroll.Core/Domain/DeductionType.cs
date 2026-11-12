namespace Payroll.Core.Domain;

public class DeductionType
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal DefaultAmount { get; set; }

    public bool IsActive { get; set; } = true;
}
