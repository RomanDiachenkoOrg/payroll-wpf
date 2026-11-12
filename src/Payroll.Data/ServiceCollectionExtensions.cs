using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Core.Calculation;
using Payroll.Core.Common;
using Payroll.Core.Security;
using Payroll.Data.Seed;
using Payroll.Data.Services;

namespace Payroll.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the EF Core context factory and the application services.
    /// The host must register an <see cref="IUserContext"/> implementation.
    /// </summary>
    public static IServiceCollection AddPayrollData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<PayrollDbContext>(options => options.UseSqlite(connectionString));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IPayrollCalculator, PayrollCalculator>();
        services.AddSingleton<PayslipGenerator>();
        services.AddSingleton<DatabaseSeeder>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();

        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IAuditService, AuditService>();
        services.AddSingleton<IDashboardService, DashboardService>();
        services.AddSingleton<IDepartmentService, DepartmentService>();
        services.AddSingleton<IEmployeeService, EmployeeService>();
        services.AddSingleton<IPayRunService, PayRunService>();
        services.AddSingleton<IReportService, ReportService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ITimesheetService, TimesheetService>();
        services.AddSingleton<IUserService, UserService>();

        return services;
    }
}
