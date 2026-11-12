using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Calculation;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed record ChartBarItem(string Label, decimal Value, double BarWidth)
{
    public string ValueText => Money.Format(Value);
}

public sealed partial class DashboardViewModel : ViewModelBase
{
    private const double MaxBarWidth = 320;

    private readonly IDashboardService _dashboard;
    private readonly INavigationService _navigation;
    private readonly ISessionService _session;

    public DashboardViewModel(IDashboardService dashboard, INavigationService navigation, ISessionService session)
    {
        _dashboard = dashboard;
        _navigation = navigation;
        _session = session;
    }

    public override string Title => "Dashboard";

    public string Greeting => $"Welcome back, {_session.CurrentUser?.DisplayName}";

    public bool IsAdmin => _session.CurrentUser?.Role == UserRole.Admin;

    [ObservableProperty]
    private int _headcount;

    [ObservableProperty]
    private int _inactiveCount;

    [ObservableProperty]
    private string _lastPayrollGross = "-";

    [ObservableProperty]
    private string _lastPayrollNet = "-";

    [ObservableProperty]
    private string _lastPayrollPeriod = "No paid payroll yet";

    [ObservableProperty]
    private int _pendingTimesheets;

    [ObservableProperty]
    private DateTime _nextPayDate;

    public ObservableCollection<ChartBarItem> Bars { get; } = new();

    public override Task OnNavigatedToAsync(object? parameter) => RefreshAsync();

    [RelayCommand]
    private Task RefreshAsync() => RunAsync(async () =>
    {
        var summary = await _dashboard.GetSummaryAsync();

        Headcount = summary.Headcount;
        InactiveCount = summary.InactiveCount;
        PendingTimesheets = summary.PendingTimesheets;
        NextPayDate = summary.NextPayDate;

        if (summary.LastPayrollPeriod is not null)
        {
            LastPayrollGross = Money.Format(summary.LastPayrollGross);
            LastPayrollNet = Money.Format(summary.LastPayrollNet);
            LastPayrollPeriod = summary.LastPayrollPeriod;
        }

        Bars.Clear();
        var max = summary.GrossByDepartment.Select(b => b.Value).DefaultIfEmpty(0m).Max();
        foreach (var bar in summary.GrossByDepartment)
        {
            var width = max == 0 ? 0 : (double)(bar.Value / max) * MaxBarWidth;
            Bars.Add(new ChartBarItem(bar.Label, bar.Value, width));
        }
    });

    [RelayCommand]
    private Task OpenPendingTimesheetsAsync() =>
        _navigation.NavigateToAsync<TimesheetsViewModel>(TimesheetStatus.Submitted);

    [RelayCommand]
    private Task OpenPayRunsAsync() => _navigation.NavigateToAsync<PayRunsViewModel>();
}
