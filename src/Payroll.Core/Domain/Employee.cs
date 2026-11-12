namespace Payroll.Core.Domain;

public class Employee
{
    public int Id { get; set; }

    public string EmployeeNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string JobTitle { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public Department? Department { get; set; }

    public DateTime HireDate { get; set; }

    public DateTime? TerminationDate { get; set; }

    public PayType PayType { get; set; }

    /// <summary>Annual salary for salaried employees.</summary>
    public decimal? AnnualSalary { get; set; }

    /// <summary>Hourly rate for hourly employees.</summary>
    public decimal? HourlyRate { get; set; }

    public bool PensionOptIn { get; set; }

    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

    public ICollection<SalaryHistory> SalaryHistory { get; set; } = new List<SalaryHistory>();

    public ICollection<EmployeeDeduction> Deductions { get; set; } = new List<EmployeeDeduction>();

    public ICollection<Timesheet> Timesheets { get; set; } = new List<Timesheet>();

    public string FullName => $"{FirstName} {LastName}";

    public bool IsActive => Status == EmployeeStatus.Active;
}
