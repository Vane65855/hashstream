using HashStream.Processor.Consuming;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HashStream.Processor.Health;

public sealed class ConsumersHealthCheck : IHealthCheck
{
    private readonly ConsumerHostedService _hostedService;

    public ConsumersHealthCheck(ConsumerHostedService hostedService)
    {
        _hostedService = hostedService;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var running = _hostedService.RunningConsumers;
        var configured = _hostedService.ConfiguredConsumers;
        var description = $"{running}/{configured} consumers running";
        return Task.FromResult(running == configured
            ? HealthCheckResult.Healthy(description)
            : HealthCheckResult.Unhealthy(description));
    }
}
