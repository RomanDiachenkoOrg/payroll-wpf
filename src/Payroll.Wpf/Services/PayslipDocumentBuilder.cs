using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Payroll.Core.Calculation;
using Payroll.Core.Domain;

namespace Payroll.Wpf.Services;

/// <summary>
/// Builds a print-friendly FlowDocument for a payslip.
/// </summary>
public sealed class PayslipDocumentBuilder
{
    public FlowDocument Build(Payslip payslip)
    {
        var employee = payslip.Employee!;
        var run = payslip.PayRun!;

        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(48),
            ColumnWidth = double.PositiveInfinity
        };

        doc.Blocks.Add(new Paragraph(new Run("Acme Corp"))
        {
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0)
        });
        doc.Blocks.Add(new Paragraph(new Run($"Payslip - {run.PeriodLabel}"))
        {
            FontSize = 14,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 0, 0, 16)
        });

        var header = NewTable(2);
        var group = new TableRowGroup();
        group.Rows.Add(Row("Employee", $"{employee.FullName} ({employee.EmployeeNumber})"));
        group.Rows.Add(Row("Department", employee.Department?.Name ?? string.Empty));
        group.Rows.Add(Row("Job title", employee.JobTitle));
        group.Rows.Add(Row("Period", $"{run.PeriodStart:d} - {run.PeriodEnd:d}"));
        group.Rows.Add(Row("Pay date", run.PayDate.ToString("d")));
        header.RowGroups.Add(group);
        doc.Blocks.Add(header);

        doc.Blocks.Add(new Paragraph(new Run("Earnings")) { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 16, 0, 4) });
        var earnings = NewTable(2);
        var eg = new TableRowGroup();
        if (payslip.PayType == PayType.Hourly)
        {
            eg.Rows.Add(Row("Regular hours", payslip.RegularHours.ToString("0.##")));
            eg.Rows.Add(Row("Overtime hours", payslip.OvertimeHours.ToString("0.##")));
        }
        else
        {
            eg.Rows.Add(Row("Monthly salary", Money.Format(payslip.Gross)));
        }

        eg.Rows.Add(Row("Gross pay", Money.Format(payslip.Gross), bold: true));
        earnings.RowGroups.Add(eg);
        doc.Blocks.Add(earnings);

        doc.Blocks.Add(new Paragraph(new Run("Deductions")) { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 16, 0, 4) });
        var deductions = NewTable(2);
        var dg = new TableRowGroup();
        dg.Rows.Add(Row("Income tax", Money.Format(payslip.IncomeTax)));
        dg.Rows.Add(Row("Social contribution", Money.Format(payslip.SocialContribution)));
        dg.Rows.Add(Row("Pension", Money.Format(payslip.Pension)));
        dg.Rows.Add(Row("Other deductions", Money.Format(payslip.OtherDeductions)));
        dg.Rows.Add(Row("Total deductions", Money.Format(payslip.TotalDeductions), bold: true));
        deductions.RowGroups.Add(dg);
        doc.Blocks.Add(deductions);

        doc.Blocks.Add(new Paragraph(new Run($"Net pay: {Money.Format(payslip.Net)}"))
        {
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 20, 0, 0)
        });

        doc.Blocks.Add(new Paragraph(new Run("All amounts in USD. This document was generated electronically."))
        {
            FontSize = 10,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 24, 0, 0)
        });

        return doc;
    }

    private static Table NewTable(int columns)
    {
        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn { Width = new GridLength(220) });
        for (var i = 1; i < columns; i++)
        {
            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        }

        return table;
    }

    private static TableRow Row(string label, string value, bool bold = false)
    {
        var row = new TableRow();
        row.Cells.Add(new TableCell(new Paragraph(new Run(label)) { Margin = new Thickness(0, 2, 0, 2), Foreground = Brushes.DimGray }));
        row.Cells.Add(new TableCell(new Paragraph(new Run(value))
        {
            Margin = new Thickness(0, 2, 0, 2),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
        }));
        return row;
    }
}
