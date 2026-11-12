using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Payroll.Core.Calculation;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Core.Security;
using Payroll.Data;
using Payroll.Data.Seed;
using Payroll.Data.Services;

namespace Payroll.Tests.Infrastructure;

/// <summary>
/// Migrated and seeded SQLite in-memory database shared by all contexts of one test.
/// </summary>
public sealed class TestDatabase : IDbContextFactory<PayrollDbContext>, IDisposable
{
    public static readonly DateTime Today = new(2026, 11, 11);

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<PayrollDbContext> _options;

    private TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<PayrollDbContext>().UseSqlite(_connection).Options;
    }

    public FixedClock Clock { get; } = new(Today.AddHours(10));

    public TestUser User { get; } = new();

    public static async Task<TestDatabase> CreateAsync(bool seed = true)
    {
        var db = new TestDatabase();
        await using var context = db.CreateDbContext();
        await context.Database.MigrateAsync();

        if (seed)
        {
            var seeder = new DatabaseSeeder(new PasswordHasher(1000), db.Clock, new PayslipGenerator(new PayrollCalculator()));
            await seeder.SeedAsync(context);
        }

        return db;
    }

    public PayrollDbContext CreateDbContext() => new(_options);

    public void SignInAs(UserRole role, int? employeeId = null, int? departmentId = null)
    {
        User.IsAuthenticated = true;
        User.Role = role;
        User.Email = $"{role.ToString().ToLowerInvariant()}@acme.test";
        User.EmployeeId = employeeId;
        User.DepartmentId = departmentId;
    }

    public void Dispose() => _connection.Dispose();
}

public sealed class FixedClock : IClock
{
    public FixedClock(DateTime now) => Now = now;

    public DateTime Now { get; set; }
}

public sealed class TestUser : IUserContext
{
    public bool IsAuthenticated { get; set; }

    public int? UserId { get; set; }

    public string Email { get; set; } = string.Empty;

    public UserRole? Role { get; set; }

    public int? EmployeeId { get; set; }

    public int? DepartmentId { get; set; }
}
