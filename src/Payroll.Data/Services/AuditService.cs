using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface IAuditService
{
    Task<IReadOnlyList<AuditLog>> QueryAsync(AuditQuery query, CancellationToken ct = default);
}

public sealed class AuditService : IAuditService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;

    public AuditService(IDbContextFactory<PayrollDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<AuditLog>> QueryAsync(AuditQuery query, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var q = db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var pattern = $"%{query.Text.Trim()}%";
            q = q.Where(a => EF.Functions.Like(a.UserEmail, pattern)
                             || EF.Functions.Like(a.Action, pattern)
                             || EF.Functions.Like(a.EntityType, pattern)
                             || (a.Details != null && EF.Functions.Like(a.Details, pattern)));
        }

        if (query.From is { } from)
        {
            q = q.Where(a => a.Timestamp >= from.Date);
        }

        if (query.To is { } to)
        {
            var end = to.Date.AddDays(1);
            q = q.Where(a => a.Timestamp < end);
        }

        return await q.OrderByDescending(a => a.Timestamp)
            .Take(query.Take)
            .ToListAsync(ct);
    }
}

internal static class AuditExtensions
{
    /// <summary>
    /// Adds an audit entry to the context; it is saved together with the business change.
    /// </summary>
    public static void Audit(
        this PayrollDbContext db,
        IUserContext user,
        IClock clock,
        string action,
        string entityType,
        int? entityId,
        string? details = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            Timestamp = clock.Now,
            UserEmail = user.AuditName(),
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details
        });
    }
}
