namespace CompanyScorecard.Application;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
