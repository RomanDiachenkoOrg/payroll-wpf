namespace Payroll.Core.Domain;

public class PayRun
{
    public int Id { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public DateTime PayDate { get; set; }

    public PayRunStatus Status { get; set; } = PayRunStatus.Draft;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? CalculatedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? ApprovedBy { get; set; }

    public DateTime? PaidAt { get; set; }

    public ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();

    public bool IsLocked => Status == PayRunStatus.Paid;

    public string PeriodLabel => PeriodStart.ToString("MMMM yyyy");
}
