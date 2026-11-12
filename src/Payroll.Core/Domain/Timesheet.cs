namespace Payroll.Core.Domain;

public class Timesheet
{
    public const int DaysPerWeek = 7;

    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    /// <summary>Monday of the week this timesheet covers.</summary>
    public DateTime WeekStart { get; set; }

    public TimesheetStatus Status { get; set; } = TimesheetStatus.Draft;

    public DateTime? SubmittedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewedBy { get; set; }

    public string? RejectionReason { get; set; }

    public string? Notes { get; set; }

    public ICollection<TimesheetEntry> Entries { get; set; } = new List<TimesheetEntry>();

    public DateTime WeekEnd => WeekStart.AddDays(DaysPerWeek - 1);

    public decimal TotalHours => Entries.Sum(e => e.Hours);

    public bool IsEditable => Status is TimesheetStatus.Draft or TimesheetStatus.Rejected;

    public static DateTime StartOfWeek(DateTime date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-diff);
    }
}
