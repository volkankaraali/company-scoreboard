using CompanyScorecard.Application;

namespace CompanyScorecard.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
