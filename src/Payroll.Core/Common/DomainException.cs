namespace Payroll.Core.Common;

/// <summary>
/// Raised when a business rule is violated. The message is safe to show to the user.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
