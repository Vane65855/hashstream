using Dapper;
using HashStream.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HashStream.Processor.Health;

public sealed class MariaDbHealthCheck : IHealthCheck
{
    private readonly MySqlConnectionFactory _connectionFactory;

    public MariaDbHealthCheck(MySqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1", cancellationToken: cancellationToken));
        return HealthCheckResult.Healthy("MariaDB reachable");
    }
}
