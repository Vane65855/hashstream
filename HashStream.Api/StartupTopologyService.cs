using HashStream.Messaging;

namespace HashStream.Api;

public sealed class StartupTopologyService : IHostedService
{
    private readonly TopologyInitializer _topologyInitializer;

    public StartupTopologyService(TopologyInitializer topologyInitializer)
    {
        _topologyInitializer = topologyInitializer;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
        => await ResiliencePipelines.Startup.ExecuteAsync(
            async token => await _topologyInitializer.DeclareAsync(token),
            cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
