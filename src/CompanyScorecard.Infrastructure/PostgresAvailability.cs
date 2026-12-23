using CompanyScorecard.Application;
using CompanyScorecard.Domain;
using Npgsql;

namespace CompanyScorecard.Infrastructure;

public sealed class PostgresAvailability : IAvailabilityProbe
{
    private readonly string _connectionString;

    public PostgresAvailability(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<Availability> CheckAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return new Availability(false);
        }

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);
            return new Availability(true);
        }
        catch (Exception)
        {
            return new Availability(false);
        }
    }
}
