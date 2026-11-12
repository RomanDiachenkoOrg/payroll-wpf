using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed record NavItem(string Title, string Glyph, string AutomationId, Func<Task> Navigate);

public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly ISessionService _session;
    private readonly IDialogService _dialogs;
    private readonly IWindowService _windows;
    private bool _syncingSelection;

    public ShellViewModel(
        INavigationService navigation,
        ISessionService session,
        IDialogService dialogs,
        IWindowService windows)
    {
        _navigation = navigation;
        _session = session;
        _dialogs = dialogs;
        _windows = windows;
        _navigation.CurrentChanged += OnCurrentChanged;
    }

    public ObservableCollection<NavItem> NavItems { get; } = new();

    [ObservableProperty]
    private NavItem? _selectedNavItem;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    private ViewModelBase? _currentViewModel;

    public string UserDisplayName => _session.CurrentUser?.DisplayName ?? string.Empty;

    public string UserEmail => _session.CurrentUser?.Email ?? string.Empty;

    public string RoleName => _session.CurrentUser?.Role switch
    {
        UserRole.Admin => "Administrator",
        UserRole.Manager => "Manager",
        UserRole.Employee => "Employee",
        _ => string.Empty
    };

    public async Task InitializeAsync()
    {
        BuildMenu();
        if (NavItems.Count > 0)
        {
            SelectedNavItem = NavItems[0];
        }

        await Task.CompletedTask;
    }

    public void Detach() => _navigation.CurrentChanged -= OnCurrentChanged;

    private void BuildMenu()
    {
        NavItems.Clear();
        var user = _session.CurrentUser;
        if (user is null)
        {
            return;
        }

        switch (user.Role)
        {
            case UserRole.Admin:
                NavItems.Add(Item<DashboardViewModel>("Dashboard", "", "NavDashboard"));
                NavItems.Add(Item<EmployeesViewModel>("Employees", "", "NavEmployees"));
                NavItems.Add(Item<TimesheetsViewModel>("Timesheets", "", "NavTimesheets"));
                NavItems.Add(Item<PayRunsViewModel>("Pay runs", "", "NavPayRuns"));
                NavItems.Add(Item<DepartmentsViewModel>("Departments", "", "NavDepartments"));
                NavItems.Add(Item<ReportsViewModel>("Reports", "", "NavReports"));
                NavItems.Add(Item<SettingsViewModel>("Settings", "", "NavSettings"));
                break;

            case UserRole.Manager:
                NavItems.Add(Item<DashboardViewModel>("Dashboard", "", "NavDashboard"));
                NavItems.Add(Item<EmployeesViewModel>("Employees", "", "NavEmployees"));
                NavItems.Add(Item<TimesheetsViewModel>("Timesheets", "", "NavTimesheets"));
                NavItems.Add(Item<ReportsViewModel>("Reports", "", "NavReports"));
                break;

            default:
                NavItems.Add(Item<EmployeeDetailViewModel>("My profile", "", "NavMyProfile", user.EmployeeId));
                NavItems.Add(Item<TimesheetsViewModel>("My timesheets", "", "NavMyTimesheets"));
                break;
        }
    }

    private NavItem Item<TViewModel>(string title, string glyph, string automationId, object? parameter = null)
        where TViewModel : ViewModelBase =>
        new(title, glyph, automationId, () => _navigation.NavigateToAsync<TViewModel>(parameter, clearHistory: true));

    partial void OnSelectedNavItemChanged(NavItem? value)
    {
        if (value is null || _syncingSelection)
        {
            return;
        }

        _ = value.Navigate();
    }

    private void OnCurrentChanged(object? sender, EventArgs e)
    {
        CurrentViewModel = _navigation.Current;
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private Task GoBackAsync() => _navigation.GoBackAsync();

    private bool CanGoBack() => _navigation.CanGoBack;

    [RelayCommand]
    private async Task SignOutAsync()
    {
        if (!_dialogs.Confirm("Do you want to sign out?", "Sign out"))
        {
            return;
        }

        Detach();
        await _windows.SignOutAsync();
    }

    /// <summary>Selects a menu entry without navigating (used when a page is opened from elsewhere).</summary>
    public void HighlightMenu(string automationId)
    {
        _syncingSelection = true;
        SelectedNavItem = NavItems.FirstOrDefault(n => n.AutomationId == automationId) ?? SelectedNavItem;
        _syncingSelection = false;
    }
}
