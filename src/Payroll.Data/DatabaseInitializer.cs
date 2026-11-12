using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Payroll.Data.Seed;

namespace Payroll.Data;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}

/// <summary>
/// Applies pending EF Core migrations and seeds demo data into an empty database.
/// </summary>
public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly DatabaseSeeder _seeder;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IDbContextFactory<PayrollDbContext> factory,
        DatabaseSeeder seeder,
        ILogger<DatabaseInitializer>? logger = null)
    {
        _factory = factory;
        _seeder = seeder;
        _logger = logger ?? NullLogger<DatabaseInitializer>.Instance;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Count > 0)
        {
            _logger.LogInformation("Applying {Count} migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
            await db.Database.MigrateAsync(ct);
        }

        if (await _seeder.SeedAsync(db, ct))
        {
            _logger.LogInformation("Seeded demo data");
        }
    }
}
