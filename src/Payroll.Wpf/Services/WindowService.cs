using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Data.Services;
using Payroll.Wpf.Views;

namespace Payroll.Wpf.Services;

public interface IWindowService
{
    void ShowLogin();

    void ShowMain();

    Task SignOutAsync();
}

/// <summary>
/// Switches between the login window and the main shell.
/// </summary>
public sealed class WindowService : IWindowService
{
    private readonly IServiceProvider _services;
    private readonly ISessionService _session;
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;

    public WindowService(IServiceProvider services, ISessionService session, INavigationService navigation, IAuthService auth)
    {
        _services = services;
        _session = session;
        _navigation = navigation;
        _auth = auth;
    }

    public void ShowLogin()
    {
        var login = _services.GetRequiredService<LoginWindow>();
        Application.Current.MainWindow = login;
        login.Show();
    }

    public void ShowMain()
    {
        var current = Application.Current.MainWindow;

        var main = _services.GetRequiredService<MainWindow>();
        Application.Current.MainWindow = main;
        main.Show();

        current?.Close();
    }

    public async Task SignOutAsync()
    {
        var email = _session.CurrentUser?.Email;
        if (email is not null)
        {
            await _auth.SignOutAsync(email);
        }

        _session.End();
        _navigation.Reset();

        var main = Application.Current.MainWindow as MainWindow;
        ShowLogin();
        main?.CloseWithoutShutdown();
    }
}
