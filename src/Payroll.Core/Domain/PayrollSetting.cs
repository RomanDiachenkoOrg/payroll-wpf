namespace Payroll.Core.Domain;

/// <summary>
/// Company-wide payroll parameters. Stored as a single row.
/// </summary>
public class PayrollSetting
{
    public int Id { get; set; }

    public decimal SocialContributionRate { get; set; } = 0.05m;

    public decimal PensionRate { get; set; } = 0.03m;

    public decimal OvertimeMultiplier { get; set; } = 1.5m;

    public decimal WeeklyOvertimeThreshold { get; set; } = 40m;

    public string Currency { get; set; } = "USD";

    /// <summary>Day of month salaries are paid.</summary>
    public int PayDay { get; set; } = 28;
}
