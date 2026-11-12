namespace Payroll.Core.Domain;

public class TaxBracket
{
    public int Id { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Lower bound of the monthly gross this bracket applies to.</summary>
    public decimal LowerBound { get; set; }

    /// <summary>Upper bound of the monthly gross; null for the top bracket.</summary>
    public decimal? UpperBound { get; set; }

    /// <summary>Rate as a fraction, e.g. 0.15 for 15%.</summary>
    public decimal Rate { get; set; }
}
