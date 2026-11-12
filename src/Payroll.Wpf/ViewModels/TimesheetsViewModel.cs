using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class TimesheetsViewModel : ViewModelBase
{
    private readonly ITimesheetService _timesheets;
    private readonly IEmployeeService _employees;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ISessionService _session;
    private bool _loading;

    public TimesheetsViewModel(
        ITimesheetService timesheets,
        IEmployeeService employees,
        INavigationService navigation,
        IDialogService dialogs,
        ISessionService session)
    {
        _timesheets = timesheets;
        _employees = employees;
        _navigation = navigation;
        _dialogs = dialogs;
        _session = session;
    }

    private User CurrentUser => _session.CurrentUser!;

    public override string Title => IsEmployee ? "My timesheets" : "Timesheets";

    public bool IsEmployee => CurrentUser.Role == UserRole.Employee;

    public bool IsAdmin => CurrentUser.Role == UserRole.Admin;

    public bool CanReviewAny => CurrentUser.Role is UserRole.Admin or UserRole.Manager;

    public ObservableCollection<TimesheetListItem> Timesheets { get; } = new();

    public ObservableCollection<EmployeeLookup> EmployeeOptions { get; } = new();

    public IReadOnlyList<FilterOption<TimesheetStatus?>> StatusOptions { get; } = new[]
    {
        new FilterOption<TimesheetStatus?>(null, "All statuses"),
        new FilterOption<TimesheetStatus?>(TimesheetStatus.Draft, "Draft"),
        new FilterOption<TimesheetStatus?>(TimesheetStatus.Submitted, "Submitted"),
        new FilterOption<TimesheetStatus?>(TimesheetStatus.Approved, "Approved"),
        new FilterOption<TimesheetStatus?>(TimesheetStatus.Rejected, "Rejected")
    };

    [ObservableProperty]
    private FilterOption<TimesheetStatus?>? _selectedStatus;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand), nameof(ApproveCommand), nameof(RejectCommand))]
    private TimesheetListItem? _selectedTimesheet;

    [ObservableProperty]
    private EmployeeLookup? _newEmployee;

    [ObservableProperty]
    private DateTime? _newWeekDate = DateTime.Today;

    [ObservableProperty]
    private bool _isNewFormOpen;

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        _loading = true;
        SelectedStatus = parameter is TimesheetStatus status
            ? StatusOptions.First(o => o.Value == status)
            : StatusOptions[0];
        _loading = false;

        if (IsAdmin)
        {
            foreach (var e in await _employees.GetActiveLookupAsync())
            {
                EmployeeOptions.Add(e);
            }
        }

        await LoadAsync();
    }

    partial void OnSelectedStatusChanged(FilterOption<TimesheetStatus?>? value)
    {
        if (!_loading)
        {
            _ = LoadAsync();
        }
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    private Task LoadAsync() => RunAsync(async () =>
    {
        var filter = new TimesheetFilter { Status = SelectedStatus?.Value };
        switch (CurrentUser.Role)
        {
            case UserRole.Employee:
                filter.EmployeeId = CurrentUser.EmployeeId ?? -1;
                break;
            case UserRole.Manager:
                filter.DepartmentId = CurrentUser.DepartmentId ?? -1;
                break;
        }

        var items = await _timesheets.GetListAsync(filter);
        Timesheets.Clear();
        foreach (var item in items)
        {
            Timesheets.Add(item);
        }
    });

    [RelayCommand]
    private void ToggleNewForm()
    {
        IsNewFormOpen = !IsNewFormOpen;
        NewWeekDate = DateTime.Today;
        NewEmployee = null;
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        var employeeId = IsAdmin ? NewEmployee?.Id : CurrentUser.EmployeeId;
        if (employeeId is null)
        {
            ErrorMessage = "Select an employee.";
            return;
        }

        if (NewWeekDate is null)
        {
            ErrorMessage = "Select a date in the week.";
            return;
        }

        Timesheet? created = null;
        var ok = await RunAsync(async () => created = await _timesheets.CreateAsync(employeeId.Value, NewWeekDate.Value));
        if (ok && created is not null)
        {
            IsNewFormOpen = false;
            await _navigation.NavigateToAsync<TimesheetEditViewModel>(created.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task OpenAsync() =>
        SelectedTimesheet is null
            ? Task.CompletedTask
            : _navigation.NavigateToAsync<TimesheetEditViewModel>(SelectedTimesheet.Id);

    private bool HasSelection() => SelectedTimesheet is not null;

    [RelayCommand(CanExecute = nameof(CanReviewSelected))]
    private async Task ApproveAsync()
    {
        var sheet = SelectedTimesheet!;
        if (!_dialogs.Confirm($"Approve {sheet.TotalHours:0.##} hours for {sheet.EmployeeName} (week of {sheet.WeekStart:d})?", "Approve timesheet"))
        {
            return;
        }

        if (await RunAsync(() => _timesheets.ApproveAsync(sheet.Id), m => _dialogs.ShowError(m)))
        {
            await LoadAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanReviewSelected))]
    private async Task RejectAsync()
    {
        var sheet = SelectedTimesheet!;
        var reason = _dialogs.Prompt("Reject timesheet", $"Why is the timesheet of {sheet.EmployeeName} being rejected?");
        if (reason is null)
        {
            return;
        }

        if (await RunAsync(() => _timesheets.RejectAsync(sheet.Id, reason), m => _dialogs.ShowError(m)))
        {
            await LoadAsync();
        }
    }

    private bool CanReviewSelected()
    {
        if (SelectedTimesheet is not { Status: TimesheetStatus.Submitted } sheet)
        {
            return false;
        }

        return CurrentUser.Role == UserRole.Admin
               || (CurrentUser.Role == UserRole.Manager
                   && CurrentUser.DepartmentId == sheet.DepartmentId
                   && CurrentUser.EmployeeId != sheet.EmployeeId);
    }
}
