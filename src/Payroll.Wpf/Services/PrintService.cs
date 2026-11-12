using System.Windows.Controls;
using System.Windows.Documents;

namespace Payroll.Wpf.Services;

public interface IPrintService
{
    /// <summary>Shows the print dialog and prints the document. Returns false when cancelled.</summary>
    bool Print(FlowDocument document, string description);
}

public sealed class PrintService : IPrintService
{
    public bool Print(FlowDocument document, string description)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        document.PageHeight = dialog.PrintableAreaHeight;
        document.PageWidth = dialog.PrintableAreaWidth;
        document.ColumnWidth = dialog.PrintableAreaWidth;

        var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        dialog.PrintDocument(paginator, description);
        return true;
    }
}
