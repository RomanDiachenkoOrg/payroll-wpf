using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Payroll.Core.Common;
using Payroll.Data;
using Payroll.Data.Services;
using Payroll.Wpf.Services;
using Payroll.Wpf.ViewModels;
using Payroll.Wpf.Views;

namespace Payroll.Wpf;

public partial class App : Application
{
    private IHost? _host;

    public static IServiceProvider Services => ((App)Current)._host!.Services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var builder = Host.CreateApplicationBuilder(e.Args);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Logging.AddFilter("Payroll", LogLevel.Information);

        var databasePath = builder.Configuration["Database:Path"] ?? DatabasePaths.GetDefaultDatabasePath();
        builder.Services.AddPayrollData(DatabasePaths.BuildConnectionString(databasePath));
        ConfigureServices(builder.Services);

        _host = builder.Build();
        await _host.StartAsync();

        try
        {
            await _host.Services.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The database could not be prepared:\n\n{ex.Message}\n\nLocation: {databasePath}",
                "Acme Payroll",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _host.Services.GetRequiredService<IWindowService>().ShowLogin();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Session / infrastructure
        services.AddSingleton<SessionService>();
        services.AddSingleton<ISessionService>(sp => sp.GetRequiredService<SessionService>());
        services.AddSingleton<IUserContext>(sp => sp.GetRequiredService<SessionService>());
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<PayslipDocumentBuilder>();

        // Windows
        services.AddTransient<LoginWindow>();
        services.AddTransient<MainWindow>();

        // View models
        services.AddTransient<LoginViewModel>();
        services.AddTransient<ShellViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<EmployeesViewModel>();
        services.AddTransient<EmployeeEditViewModel>();
        services.AddTransient<EmployeeDetailViewModel>();
        services.AddTransient<TimesheetsViewModel>();
        services.AddTransient<TimesheetEditViewModel>();
        services.AddTransient<PayRunsViewModel>();
        services.AddTransient<PayRunDetailViewModel>();
        services.AddTransient<PayslipViewModel>();
        services.AddTransient<DepartmentsViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<SettingsViewModel>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var message = e.Exception is DomainException domain ? domain.Message : e.Exception.ToString();
        MessageBox.Show(message, "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
