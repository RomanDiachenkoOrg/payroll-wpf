using Payroll.Core.Domain;

namespace Payroll.Data.Services;

/// <summary>
/// Information about the signed-in user, used for authorization checks and auditing.
/// </summary>
public interface IUserContext
{
    bool IsAuthenticated { get; }

    int? UserId { get; }

    string Email { get; }

    UserRole? Role { get; }

    int? EmployeeId { get; }

    int? DepartmentId { get; }
}

public static class UserContextExtensions
{
    public static bool IsAdmin(this IUserContext user) => user.Role == UserRole.Admin;

    public static bool IsManager(this IUserContext user) => user.Role == UserRole.Manager;

    public static string AuditName(this IUserContext user) =>
        user.IsAuthenticated && !string.IsNullOrEmpty(user.Email) ? user.Email : "system";
}
