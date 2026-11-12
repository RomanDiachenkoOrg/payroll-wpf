using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class DayEntryViewModel : ObservableValidator
{
    public DayEntryViewModel(DateTime date, decimal hours, bool isEditable)
    {
        Date = date;
        _hours = hours;
        IsEditable = isEditable;
    }

    public DateTime Date { get; }

    public string DayName => Date.ToString("ddd");

    public string AutomationId => $"Hours{Date:ddd}";

    public bool IsEditable { get; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "0", "24", ErrorMessage = "0-24",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    private decimal _hours;

    public bool Validate()
    {
        ValidateAllProperties();
        return !HasErrors;
    }
}

public sealed partial class TimesheetEditViewModel : ViewModelBase
{
    private readonly ITimesheetService _timesheets;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ISessionService _session;

    public TimesheetEditViewModel(
        ITimesheetService timesheets,
        INavigationService navigation,
        IDialogService dialogs,
        ISessionService session)
    {
        _timesheets = timesheets;
        _navigation = navigation;
        _dialogs = dialogs;
        _session = session;
    }

    public override string Title => Sheet is null ? "Timesheet" : $"Timesheet · {Sheet.Employee?.FullName}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(WeekLabel), nameof(IsEditable), nameof(CanReview), nameof(Status))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SubmitCommand), nameof(ApproveCommand), nameof(RejectCommand))]
    private Timesheet? _sheet;

    public ObservableCollection<DayEntryViewModel> Days { get; } = new();

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private decimal _totalHours;

    public TimesheetStatus? Status => Sheet?.Status;

    public string WeekLabel => Sheet is null ? string.Empty : $"Week of {Sheet.WeekStart:D} - {Sheet.WeekEnd:d}";

    public bool IsEditable
    {
        get
        {
            var user = _session.CurrentUser;
            return Sheet is { IsEditable: true } s
                   && user is not null
                   && (user.Role == UserRole.Admin || user.EmployeeId == s.EmployeeId);
        }
    }

    public bool CanReview
    {
        get
        {
            var user = _session.CurrentUser;
            if (Sheet is not { Status: TimesheetStatus.Submitted } s || user is null)
            {
                return false;
            }

            return user.Role == UserRole.Admin
                   || (user.Role == UserRole.Manager && user.DepartmentId == s.Employee?.DepartmentId && user.EmployeeId != s.EmployeeId);
        }
    }

    public override Task OnNavigatedToAsync(object? parameter) =>
        parameter is int id ? LoadAsync(id) : Task.CompletedTask;

    private Task LoadAsync(int id) => RunAsync(async () =>
    {
        foreach (var day in Days)
        {
            day.PropertyChanged -= OnDayChanged;
        }

        Days.Clear();
        Sheet = await _timesheets.GetAsync(id);
        if (Sheet is null)
        {
            ErrorMessage = "Timesheet not found.";
            return;
        }

        var editable = IsEditable;
        for (var i = 0; i < Timesheet.DaysPerWeek; i++)
        {
            var date = Sheet.WeekStart.AddDays(i);
            var hours = Sheet.Entries.FirstOrDefault(e => e.WorkDate.Date == date)?.Hours ?? 0m;
            var day = new DayEntryViewModel(date, hours, editable);
            day.PropertyChanged += OnDayChanged;
            Days.Add(day);
        }

        Notes = Sheet.Notes;
        RecalculateTotal();
    });

    private void OnDayChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DayEntryViewModel.Hours))
        {
            RecalculateTotal();
        }
    }

    private void RecalculateTotal() => TotalHours = Days.Sum(d => d.Hours);

    [RelayCommand(CanExecute = nameof(IsEditable))]
    private async Task SaveAsync()
    {
        if (await SaveCoreAsync())
        {
            await LoadAsync(Sheet!.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(IsEditable))]
    private async Task SubmitAsync()
    {
        if (!await SaveCoreAsync())
        {
            return;
        }

        if (!_dialogs.Confirm($"Submit {TotalHours:0.##} hours for approval? You will not be able to change them afterwards.", "Submit timesheet"))
        {
            return;
        }

        var id = Sheet!.Id;
        if (await RunAsync(() => _timesheets.SubmitAsync(id)))
        {
            await LoadAsync(id);
        }
    }

    private async Task<bool> SaveCoreAsync()
    {
        if (Sheet is null)
        {
            return false;
        }

        var allValid = Days.Select(d => d.Validate()).ToList().All(v => v);
        if (!allValid)
        {
            ErrorMessage = "Hours per day must be between 0 and 24.";
            return false;
        }

        var id = Sheet.Id;
        var hours = Days.Select(d => d.Hours).ToList();
        return await RunAsync(() => _timesheets.SaveAsync(id, hours, Notes));
    }

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ApproveAsync()
    {
        var id = Sheet!.Id;
        if (await RunAsync(() => _timesheets.ApproveAsync(id)))
        {
            await LoadAsync(id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task RejectAsync()
    {
        var reason = _dialogs.Prompt("Reject timesheet", "Reason for rejection:");
        if (reason is null)
        {
            return;
        }

        var id = Sheet!.Id;
        if (await RunAsync(() => _timesheets.RejectAsync(id, reason)))
        {
            await LoadAsync(id);
        }
    }

    [RelayCommand]
    private Task BackAsync() => _navigation.GoBackAsync();
}
