namespace Payroll.Core.Domain;

public class TimesheetEntry
{
    public const decimal MaxHoursPerDay = 24m;

    public int Id { get; set; }

    public int TimesheetId { get; set; }

    public Timesheet? Timesheet { get; set; }

    public DateTime WorkDate { get; set; }

    public decimal Hours { get; set; }
}
