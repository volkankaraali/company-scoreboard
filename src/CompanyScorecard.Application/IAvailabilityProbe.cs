using CompanyScorecard.Domain;

namespace CompanyScorecard.Application;

public interface IAvailabilityProbe
{
    Task<Availability> CheckAsync(CancellationToken cancellationToken);
}
