using System.Globalization;

namespace Payroll.Core.Calculation;

public static class Money
{
    public const string DefaultCurrency = "USD";

    private static readonly CultureInfo UsCulture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Rounds an amount to whole cents.</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2);

    public static string Format(decimal amount) => amount.ToString("C2", UsCulture);

    /// <summary>Invariant representation used in exports.</summary>
    public static string ToInvariant(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);
}
