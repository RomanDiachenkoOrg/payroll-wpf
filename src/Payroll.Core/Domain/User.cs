namespace Payroll.Core.Domain;

public class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    /// <summary>Linked employee record (used for self-service screens).</summary>
    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    /// <summary>Department a manager is responsible for.</summary>
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }
}
