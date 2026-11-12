using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public sealed record EmployeeListItem(
    int Id,
    string EmployeeNumber,
    string FullName,
    string Email,
    int DepartmentId,
    string DepartmentName,
    string JobTitle,
    PayType PayType,
    decimal? AnnualSalary,
    decimal? HourlyRate,
    DateTime HireDate,
    EmployeeStatus Status)
{
    public string RateDisplay => PayType == PayType.Salaried
        ? $"{AnnualSalary:N0} / yr"
        : $"{HourlyRate:N2} / hr";
}

public sealed record EmployeeLookup(int Id, string FullName, int DepartmentId);

public sealed class EmployeeQuery
{
    public string? Search { get; set; }

    public int? DepartmentId { get; set; }

    public EmployeeStatus? Status { get; set; }

    public string SortBy { get; set; } = EmployeeSortFields.Name;

    public bool Descending { get; set; }

    /// <summary>1-based page number.</summary>
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}

public static class EmployeeSortFields
{
    public const string Number = "EmployeeNumber";
    public const string Name = "FullName";
    public const string Email = "Email";
    public const string Department = "DepartmentName";
    public const string JobTitle = "JobTitle";
    public const string HireDate = "HireDate";
    public const string Rate = "RateDisplay";
    public const string Status = "Status";
}

public sealed class EmployeeEditModel
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string JobTitle { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public DateTime HireDate { get; set; }

    public PayType PayType { get; set; }

    public decimal? AnnualSalary { get; set; }

    public decimal? HourlyRate { get; set; }

    public bool PensionOptIn { get; set; }

    public static EmployeeEditModel From(Employee e) => new()
    {
        FirstName = e.FirstName,
        LastName = e.LastName,
        Email = e.Email,
        Phone = e.Phone,
        JobTitle = e.JobTitle,
        DepartmentId = e.DepartmentId,
        HireDate = e.HireDate,
        PayType = e.PayType,
        AnnualSalary = e.AnnualSalary,
        HourlyRate = e.HourlyRate,
        PensionOptIn = e.PensionOptIn
    };
}

public sealed record DepartmentSummary(
    int Id,
    string Name,
    string Code,
    string? CostCenter,
    int ActiveEmployees,
    int TotalEmployees);

public sealed record TimesheetListItem(
    int Id,
    int EmployeeId,
    string EmployeeName,
    int DepartmentId,
    string DepartmentName,
    DateTime WeekStart,
    decimal TotalHours,
    TimesheetStatus Status,
    DateTime? SubmittedAt,
    string? ReviewedBy,
    string? RejectionReason)
{
    public DateTime WeekEnd => WeekStart.AddDays(6);
}

public sealed class TimesheetFilter
{
    public TimesheetStatus? Status { get; set; }

    public int? EmployeeId { get; set; }

    public int? DepartmentId { get; set; }
}

public sealed record PayRunListItem(
    int Id,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    DateTime PayDate,
    PayRunStatus Status,
    int PayslipCount,
    decimal TotalGross,
    decimal TotalNet)
{
    public string PeriodLabel => PeriodStart.ToString("MMMM yyyy");

    public bool IsLocked => Status == PayRunStatus.Paid;
}

public sealed record DepartmentCostRow(
    string Department,
    int Employees,
    decimal Gross,
    decimal IncomeTax,
    decimal SocialContribution,
    decimal Pension,
    decimal OtherDeductions,
    decimal Net);

public sealed record DashboardSummary(
    int Headcount,
    int InactiveCount,
    decimal LastPayrollGross,
    decimal LastPayrollNet,
    string? LastPayrollPeriod,
    int PendingTimesheets,
    DateTime NextPayDate,
    IReadOnlyList<ChartBar> GrossByDepartment);

public sealed record ChartBar(string Label, decimal Value);

public sealed record UserListItem(
    int Id,
    string Email,
    string DisplayName,
    UserRole Role,
    string? DepartmentName,
    bool IsActive,
    DateTime? LastLoginAt);

public sealed class AuditQuery
{
    public string? Text { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public int Take { get; set; } = 500;
}
