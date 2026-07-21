using HashStream.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HashStream.Processor.Health;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly RabbitMqConnectionProvider _connectionProvider;

    public RabbitMqHealthCheck(RabbitMqConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);
        return connection.IsOpen
            ? HealthCheckResult.Healthy("RabbitMQ connection open")
            : HealthCheckResult.Unhealthy("RabbitMQ connection is not open");
    }
}
