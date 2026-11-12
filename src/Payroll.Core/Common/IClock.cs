namespace Payroll.Core.Common;

public interface IClock
{
    DateTime Now { get; }

    DateTime Today => Now.Date;
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
