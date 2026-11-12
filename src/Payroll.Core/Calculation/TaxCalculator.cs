namespace Payroll.Core.Calculation;

/// <summary>
/// Progressive (marginal) income tax on monthly gross pay.
/// </summary>
public sealed class TaxCalculator
{
    private readonly IReadOnlyList<TaxBracketRule> _brackets;

    public TaxCalculator(IReadOnlyList<TaxBracketRule> brackets)
    {
        _brackets = brackets;
    }

    public decimal Calculate(decimal monthlyGross)
    {
        if (monthlyGross <= 0)
        {
            return 0m;
        }

        decimal tax = 0m;
        foreach (var bracket in _brackets)
        {
            if (monthlyGross <= bracket.LowerBound)
            {
                break;
            }

            var top = bracket.UpperBound is { } upper ? Math.Min(monthlyGross, upper) : monthlyGross;
            var taxable = top - bracket.LowerBound;
            if (taxable > 0)
            {
                tax += taxable * bracket.Rate;
            }
        }

        return Money.Round(tax);
    }
}
