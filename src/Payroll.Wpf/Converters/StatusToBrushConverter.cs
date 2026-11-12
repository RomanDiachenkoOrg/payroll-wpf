using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Payroll.Core.Domain;

namespace Payroll.Wpf.Converters;

/// <summary>
/// Maps timesheet / pay run / employee statuses to a light badge background.
/// </summary>
public sealed class StatusToBrushConverter : IValueConverter
{
    private static readonly Brush Grey = Freeze(new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)));
    private static readonly Brush Blue = Freeze(new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE)));
    private static readonly Brush Amber = Freeze(new SolidColorBrush(Color.FromRgb(0xFE, 0xF3, 0xC7)));
    private static readonly Brush Green = Freeze(new SolidColorBrush(Color.FromRgb(0xDC, 0xFC, 0xE7)));
    private static readonly Brush Red = Freeze(new SolidColorBrush(Color.FromRgb(0xFE, 0xE2, 0xE2)));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        TimesheetStatus.Submitted => Amber,
        TimesheetStatus.Approved => Green,
        TimesheetStatus.Rejected => Red,
        PayRunStatus.Calculated => Blue,
        PayRunStatus.Approved => Amber,
        PayRunStatus.Paid => Green,
        EmployeeStatus.Active => Green,
        EmployeeStatus.Inactive => Grey,
        _ => Grey
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static Brush Freeze(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}

/// <summary>
/// Shows a fraction (0.15) as a percentage number (15) for editing, and back.
/// </summary>
public sealed class PercentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal d ? (d * 100m).ToString("0.##", culture) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = (value as string)?.Trim().TrimEnd('%');
        if (decimal.TryParse(text, NumberStyles.Number, culture, out var percent))
        {
            return percent / 100m;
        }

        return Binding.DoNothing;
    }
}
