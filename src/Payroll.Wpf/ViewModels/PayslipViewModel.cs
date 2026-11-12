using System.IO;
using System.Windows.Documents;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Core.Export;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class PayslipViewModel : ViewModelBase
{
    private readonly IPayRunService _payRuns;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IPrintService _print;
    private readonly PayslipDocumentBuilder _documents;

    public PayslipViewModel(
        IPayRunService payRuns,
        INavigationService navigation,
        IDialogService dialogs,
        IPrintService print,
        PayslipDocumentBuilder documents)
    {
        _payRuns = payRuns;
        _navigation = navigation;
        _dialogs = dialogs;
        _print = print;
        _documents = documents;
    }

    public override string Title => Payslip is null
        ? "Payslip"
        : $"Payslip · {Payslip.Employee?.FullName} · {Payslip.PayRun?.PeriodLabel}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(IsHourly))]
    [NotifyCanExecuteChangedFor(nameof(PrintCommand), nameof(ExportCsvCommand))]
    private Payslip? _payslip;

    [ObservableProperty]
    private FlowDocument? _document;

    public bool IsHourly => Payslip?.PayType == PayType.Hourly;

    public override Task OnNavigatedToAsync(object? parameter) => parameter is int id
        ? RunAsync(async () =>
        {
            Payslip = await _payRuns.GetPayslipAsync(id);
            Document = Payslip is null ? null : _documents.Build(Payslip);
            if (Payslip is null)
            {
                ErrorMessage = "Payslip not found.";
            }
        })
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(HasPayslip))]
    private void Print()
    {
        // A FlowDocument can only belong to one viewer, so print a fresh copy.
        var copy = _documents.Build(Payslip!);
        _print.Print(copy, Title);
    }

    [RelayCommand(CanExecute = nameof(HasPayslip))]
    private void ExportCsv()
    {
        var p = Payslip!;
        var path = _dialogs.AskSavePath($"payslip-{p.Employee!.EmployeeNumber}-{p.PayRun!.PeriodStart:yyyy-MM}.csv");
        if (path is null)
        {
            return;
        }

        var csv = new CsvBuilder()
            .AddRow("Item", "Amount")
            .AddRow("Employee", $"{p.Employee.FullName} ({p.Employee.EmployeeNumber})")
            .AddRow("Period", p.PayRun.PeriodLabel)
            .AddRow("Regular hours", p.RegularHours)
            .AddRow("Overtime hours", p.OvertimeHours)
            .AddRow("Gross", p.Gross)
            .AddRow("Income tax", p.IncomeTax)
            .AddRow("Social contribution", p.SocialContribution)
            .AddRow("Pension", p.Pension)
            .AddRow("Other deductions", p.OtherDeductions)
            .AddRow("Net", p.Net);

        File.WriteAllText(path, csv.ToString());
        _dialogs.ShowInfo($"Payslip exported to {path}.");
    }

    private bool HasPayslip() => Payslip is not null;

    [RelayCommand]
    private Task BackAsync() => _navigation.GoBackAsync();
}
