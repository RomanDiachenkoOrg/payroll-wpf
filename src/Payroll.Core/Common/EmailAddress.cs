using System.Text.RegularExpressions;

namespace Payroll.Core.Common;

public static partial class EmailAddress
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Pattern().IsMatch(value.Trim());

    public static string Normalize(string value) => value.Trim().ToLowerInvariant();
}
