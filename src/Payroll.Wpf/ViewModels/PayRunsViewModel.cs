using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class PayRunsViewModel : ViewModelBase
{
    private readonly IPayRunService _payRuns;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    public PayRunsViewModel(IPayRunService payRuns, INavigationService navigation, IDialogService dialogs)
    {
        _payRuns = payRuns;
        _navigation = navigation;
        _dialogs = dialogs;

        var next = DateTime.Today.AddMonths(1);
        _newYear = next.Year;
        _newMonth = next.Month;
    }

    public override string Title => "Pay runs";

    public ObservableCollection<PayRunListItem> PayRuns { get; } = new();

    public IReadOnlyList<int> Months { get; } = Enumerable.Range(1, 12).ToList();

    public IReadOnlyList<int> Years { get; } = Enumerable.Range(DateTime.Today.Year - 2, 4).ToList();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand), nameof(DeleteCommand))]
    private PayRunListItem? _selectedPayRun;

    [ObservableProperty]
    private int _newYear;

    [ObservableProperty]
    private int _newMonth;

    public override Task OnNavigatedToAsync(object? parameter) => LoadAsync();

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    private Task LoadAsync() => RunAsync(async () =>
    {
        PayRuns.Clear();
        foreach (var run in await _payRuns.GetAllAsync())
        {
            PayRuns.Add(run);
        }
    });

    [RelayCommand]
    private async Task CreateAsync()
    {
        PayRun? created = null;
        if (await RunAsync(async () => created = await _payRuns.CreateAsync(NewYear, NewMonth)) && created is not null)
        {
            await _navigation.NavigateToAsync<PayRunDetailViewModel>(created.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task OpenAsync() =>
        SelectedPayRun is null ? Task.CompletedTask : _navigation.NavigateToAsync<PayRunDetailViewModel>(SelectedPayRun.Id);

    private bool HasSelection() => SelectedPayRun is not null;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        var run = SelectedPayRun!;
        if (!_dialogs.Confirm($"Delete the {run.PeriodLabel} pay run and its payslips?", "Delete pay run"))
        {
            return;
        }

        if (await RunAsync(() => _payRuns.DeleteAsync(run.Id), m => _dialogs.ShowError(m)))
        {
            await LoadAsync();
        }
    }

    private bool CanDelete() => SelectedPayRun is { Status: PayRunStatus.Draft or PayRunStatus.Calculated };
}
