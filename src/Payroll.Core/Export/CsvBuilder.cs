using System.Globalization;
using System.Text;

namespace Payroll.Core.Export;

/// <summary>
/// Minimal RFC 4180 CSV builder.
/// </summary>
public sealed class CsvBuilder
{
    private readonly StringBuilder _sb = new();
    private readonly char _separator;

    public CsvBuilder(char separator = ',')
    {
        _separator = separator;
    }

    public CsvBuilder AddRow(params object?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (i > 0)
            {
                _sb.Append(_separator);
            }

            _sb.Append(Escape(FormatValue(values[i])));
        }

        _sb.Append("\r\n");
        return this;
    }

    public override string ToString() => _sb.ToString();

    private static string FormatValue(object? value) => value switch
    {
        null => string.Empty,
        decimal d => d.ToString("0.00", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private string Escape(string value)
    {
        var mustQuote = value.IndexOfAny(new[] { _separator, '"', '\r', '\n' }) >= 0;
        if (!mustQuote)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
