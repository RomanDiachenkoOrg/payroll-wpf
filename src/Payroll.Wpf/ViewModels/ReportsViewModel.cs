using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Export;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class ReportsViewModel : ViewModelBase
{
    private readonly IReportService _reports;
    private readonly IDialogService _dialogs;

    public ReportsViewModel(IReportService reports, IDialogService dialogs)
    {
        _reports = reports;
        _dialogs = dialogs;

        var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _from = thisMonth.AddMonths(-3);
        _to = thisMonth;
    }

    public override string Title => "Reports";

    public ObservableCollection<DepartmentCostRow> Rows { get; } = new();

    [ObservableProperty]
    private DateTime? _from;

    [ObservableProperty]
    private DateTime? _to;

    [ObservableProperty]
    private DepartmentCostRow? _total;

    public override Task OnNavigatedToAsync(object? parameter) => RunReportAsync();

    [RelayCommand]
    private Task RunReportAsync() => RunAsync(async () =>
    {
        if (From is null || To is null || From > To)
        {
            ErrorMessage = "Choose a valid period (From must be before To).";
            return;
        }

        var rows = await _reports.GetCostByDepartmentAsync(From.Value, To.Value);
        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(row);
        }

        Total = rows.Count == 0
            ? null
            : new DepartmentCostRow(
                "Total",
                rows.Sum(r => r.Employees),
                rows.Sum(r => r.Gross),
                rows.Sum(r => r.IncomeTax),
                rows.Sum(r => r.SocialContribution),
                rows.Sum(r => r.Pension),
                rows.Sum(r => r.OtherDeductions),
                rows.Sum(r => r.Net));
    });

    [RelayCommand]
    private void ExportCsv()
    {
        if (Rows.Count == 0)
        {
            _dialogs.ShowInfo("There is nothing to export for this period.");
            return;
        }

        var path = _dialogs.AskSavePath($"payroll-cost-{From:yyyy-MM}-{To:yyyy-MM}.csv");
        if (path is null)
        {
            return;
        }

        var csv = new CsvBuilder();
        csv.AddRow("Department", "Employees", "Gross", "Income tax", "Social contribution", "Pension", "Other deductions", "Net");
        foreach (var r in Total is null ? Rows : Rows.Append(Total))
        {
            csv.AddRow(r.Department, r.Employees, r.Gross, r.IncomeTax, r.SocialContribution, r.Pension, r.OtherDeductions, r.Net);
        }

        File.WriteAllText(path, csv.ToString());
        _dialogs.ShowInfo($"Report exported to {path}.");
    }
}
