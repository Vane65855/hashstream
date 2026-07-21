using Dapper;
using HashStream.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HashStream.Api.Health;

public sealed class DatabaseSchemaHealthCheck : IHealthCheck
{
    private readonly MySqlConnectionFactory _connectionFactory;

    public DatabaseSchemaHealthCheck(MySqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.OpenAsync(cancellationToken);
        var tableCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = 'hash_daily_counts'",
            cancellationToken: cancellationToken));
        return tableCount == 1
            ? HealthCheckResult.Healthy("MariaDB reachable, schema migrated")
            : HealthCheckResult.Unhealthy("MariaDB reachable but the schema is not migrated yet");
    }
}
