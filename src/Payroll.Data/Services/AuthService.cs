using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Core.Security;

namespace Payroll.Data.Services;

public sealed record SignInResult(bool Succeeded, User? User, string? Error)
{
    public static SignInResult Success(User user) => new(true, user, null);

    public static SignInResult Failure(string error) => new(false, null, error);
}

public interface IAuthService
{
    Task<SignInResult> SignInAsync(string email, string password, CancellationToken ct = default);

    Task SignOutAsync(string email, CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    public const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IPasswordHasher _hasher;
    private readonly IClock _clock;

    public AuthService(IDbContextFactory<PayrollDbContext> factory, IPasswordHasher hasher, IClock clock)
    {
        _factory = factory;
        _hasher = hasher;
        _clock = clock;
    }

    public async Task<SignInResult> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return SignInResult.Failure(InvalidCredentialsMessage);
        }

        var normalized = EmailAddress.Normalize(email);

        await using var db = await _factory.CreateDbContextAsync(ct);
        var user = await db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Email == normalized, ct);

        if (user is null || !_hasher.Verify(password, user.PasswordHash))
        {
            AddAudit(db, normalized, "LoginFailed", user?.Id);
            await db.SaveChangesAsync(ct);
            return SignInResult.Failure(InvalidCredentialsMessage);
        }

        if (!user.IsActive)
        {
            AddAudit(db, normalized, "LoginFailed", user.Id, "Account disabled");
            await db.SaveChangesAsync(ct);
            return SignInResult.Failure("Your account is disabled. Contact an administrator.");
        }

        user.LastLoginAt = _clock.Now;
        AddAudit(db, normalized, "Login", user.Id);
        await db.SaveChangesAsync(ct);

        return SignInResult.Success(user);
    }

    public async Task SignOutAsync(string email, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        AddAudit(db, email, "Logout", null);
        await db.SaveChangesAsync(ct);
    }

    private void AddAudit(PayrollDbContext db, string email, string action, int? userId, string? details = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            Timestamp = _clock.Now,
            UserEmail = email,
            Action = action,
            EntityType = nameof(User),
            EntityId = userId,
            Details = details
        });
    }
}
