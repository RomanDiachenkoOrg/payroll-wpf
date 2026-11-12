using Payroll.Core.Domain;
using Payroll.Data.Services;

namespace Payroll.Wpf.Services;

public interface ISessionService
{
    User? CurrentUser { get; }

    bool IsAuthenticated { get; }

    void Start(User user);

    void End();
}

/// <summary>
/// Holds the signed-in user for the lifetime of the main window.
/// </summary>
public sealed class SessionService : ISessionService, IUserContext
{
    public User? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public int? UserId => CurrentUser?.Id;

    public string Email => CurrentUser?.Email ?? string.Empty;

    public UserRole? Role => CurrentUser?.Role;

    public int? EmployeeId => CurrentUser?.EmployeeId;

    public int? DepartmentId => CurrentUser?.DepartmentId;

    public void Start(User user)
    {
        CurrentUser = user;
    }

    public void End()
    {
        CurrentUser = null;
    }
}
