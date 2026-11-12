using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Payroll.Data;

/// <summary>
/// Used by <c>dotnet ef</c> when adding migrations.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PayrollDbContext>
{
    public PayrollDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PayrollDbContext>()
            .UseSqlite("Data Source=payroll.design.db")
            .Options;

        return new PayrollDbContext(options);
    }
}
