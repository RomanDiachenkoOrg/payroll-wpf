using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IUserService
{
    Task<IReadOnlyList<UserListItem>> GetAllAsync(CancellationToken ct = default);

    Task SetActiveAsync(int userId, bool isActive, CancellationToken ct = default);
}

public sealed class UserService : IUserService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public UserService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UserListItem>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Users.AsNoTracking()
            .OrderBy(u => u.Role).ThenBy(u => u.Email)
            .Select(u => new UserListItem(
                u.Id,
                u.Email,
                u.DisplayName,
                u.Role,
                u.Department != null ? u.Department.Name : null,
                u.IsActive,
                u.LastLoginAt))
            .ToListAsync(ct);
    }

    public async Task SetActiveAsync(int userId, bool isActive, CancellationToken ct = default)
    {
        if (!_user.IsAdmin())
        {
            throw new DomainException("Only administrators can manage users.");
        }

        if (!isActive && _user.UserId == userId)
        {
            throw new DomainException("You cannot disable your own account.");
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                   ?? throw new DomainException("User not found.");

        user.IsActive = isActive;
        db.Audit(_user, _clock, isActive ? "EnableUser" : "DisableUser", nameof(User), user.Id, user.Email);
        await db.SaveChangesAsync(ct);
    }
}
