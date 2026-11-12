using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Core.Export;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class PayRunDetailViewModel : ViewModelBase
{
    private readonly IPayRunService _payRuns;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    public PayRunDetailViewModel(IPayRunService payRuns, INavigationService navigation, IDialogService dialogs)
    {
        _payRuns = payRuns;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    public override string Title => Run is null ? "Pay run" : $"Pay run · {Run.PeriodLabel}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Status), nameof(IsLocked), nameof(TotalGross), nameof(TotalNet), nameof(TotalDeductions))]
    [NotifyCanExecuteChangedFor(nameof(CalculateCommand), nameof(ApproveCommand), nameof(MarkPaidCommand), nameof(ExportCommand))]
    private PayRun? _run;

    public ObservableCollection<Payslip> Payslips { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenPayslipCommand))]
    private Payslip? _selectedPayslip;

    public PayRunStatus? Status => Run?.Status;

    public bool IsLocked => Run?.IsLocked == true;

    public decimal TotalGross => Payslips.Sum(p => p.Gross);

    public decimal TotalNet => Payslips.Sum(p => p.Net);

    public decimal TotalDeductions => Payslips.Sum(p => p.TotalDeductions);

    public override Task OnNavigatedToAsync(object? parameter) =>
        parameter is int id ? LoadAsync(id) : Task.CompletedTask;

    private Task LoadAsync(int id) => RunAsync(async () =>
    {
        var run = await _payRuns.GetAsync(id);
        Payslips.Clear();
        foreach (var p in run?.Payslips ?? Enumerable.Empty<Payslip>())
        {
            Payslips.Add(p);
        }

        Run = run;
        if (run is null)
        {
            ErrorMessage = "Pay run not found.";
        }
    });

    [RelayCommand(CanExecute = nameof(CanCalculate))]
    private async Task CalculateAsync()
    {
        var id = Run!.Id;
        if (await RunAsync(() => _payRuns.CalculateAsync(id)))
        {
            await LoadAsync(id);
        }
    }

    private bool CanCalculate() => Run is { Status: PayRunStatus.Draft or PayRunStatus.Calculated };

    [RelayCommand(CanExecute = nameof(CanApprove))]
    private async Task ApproveAsync()
    {
        var run = Run!;
        if (!_dialogs.Confirm($"Approve the {run.PeriodLabel} pay run ({Payslips.Count} payslips, net {TotalNet:C2})?", "Approve pay run"))
        {
            return;
        }

        if (await RunAsync(() => _payRuns.ApproveAsync(run.Id)))
        {
            await LoadAsync(run.Id);
        }
    }

    private bool CanApprove() => Run is { Status: PayRunStatus.Calculated };

    [RelayCommand(CanExecute = nameof(CanMarkPaid))]
    private async Task MarkPaidAsync()
    {
        var run = Run!;
        if (!_dialogs.Confirm($"Mark the {run.PeriodLabel} pay run as paid? It will be locked and can no longer be changed.", "Mark as paid"))
        {
            return;
        }

        if (await RunAsync(() => _payRuns.MarkPaidAsync(run.Id)))
        {
            await LoadAsync(run.Id);
        }
    }

    private bool CanMarkPaid() => Run is { IsLocked: false, Status: not PayRunStatus.Draft };

    [RelayCommand(CanExecute = nameof(CanExport))]
    private void Export()
    {
        var run = Run!;
        var path = _dialogs.AskSavePath($"payrun-{run.PeriodStart:yyyy-MM}.csv");
        if (path is null)
        {
            return;
        }

        var csv = new CsvBuilder();
        csv.AddRow("Employee number", "Employee", "Department", "Pay type", "Regular hours", "Overtime hours",
            "Gross", "Income tax", "Social contribution", "Pension", "Other deductions", "Net");
        foreach (var p in Payslips)
        {
            csv.AddRow(p.Employee!.EmployeeNumber, p.Employee.FullName, p.Employee.Department?.Name, p.PayType,
                p.RegularHours, p.OvertimeHours, p.Gross, p.IncomeTax, p.SocialContribution, p.Pension,
                p.OtherDeductions, p.Net);
        }

        File.WriteAllText(path, csv.ToString());
        _dialogs.ShowInfo($"Exported {Payslips.Count} payslips to {path}.");
    }

    private bool CanExport() => Run is not null && Run.Status != PayRunStatus.Draft;

    [RelayCommand(CanExecute = nameof(HasPayslip))]
    private Task OpenPayslipAsync() =>
        SelectedPayslip is null ? Task.CompletedTask : _navigation.NavigateToAsync<PayslipViewModel>(SelectedPayslip.Id);

    private bool HasPayslip() => SelectedPayslip is not null;

    [RelayCommand]
    private Task BackAsync() => _navigation.GoBackAsync();
}
