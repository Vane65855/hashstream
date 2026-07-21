using HashStream.Contracts;
using HashStream.Messaging;
using HashStream.Persistence;
using Microsoft.Extensions.Options;

namespace HashStream.Processor.Consuming;

public sealed class ConsumerHostedService : IHostedService
{
    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly TopologyInitializer _topologyInitializer;
    private readonly MigrationRunner _migrationRunner;
    private readonly HashWriteGateway _gateway;
    private readonly ProcessorOptions _options;
    private readonly ILogger<ConsumerHostedService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly List<HashConsumer> _consumers = [];

    public ConsumerHostedService(
        RabbitMqConnectionProvider connectionProvider,
        TopologyInitializer topologyInitializer,
        MigrationRunner migrationRunner,
        HashWriteGateway gateway,
        IOptions<ProcessorOptions> options,
        ILogger<ConsumerHostedService> logger,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _connectionProvider = connectionProvider;
        _topologyInitializer = topologyInitializer;
        _migrationRunner = migrationRunner;
        _gateway = gateway;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public int RunningConsumers => _consumers.Count(consumer => consumer.IsRunning);

    public int ConfiguredConsumers => _options.ConsumerCount;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await ResiliencePipelines.Startup.ExecuteAsync(
            async token => await _migrationRunner.RunAsync(token),
            cancellationToken);
        await ResiliencePipelines.Startup.ExecuteAsync(
            async token => await _topologyInitializer.DeclareAsync(token),
            cancellationToken);

        for (var index = 0; index < _options.ConsumerCount; index++)
        {
            var consumer = new HashConsumer(index, _connectionProvider, _gateway, _options, _logger, _timeProvider);
            await consumer.StartAsync(cancellationToken);
            _consumers.Add(consumer);
        }

        ConsumerLog.FleetStarted(_logger, _consumers.Count, MessagingNames.Queue);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.StopAsync(cancellationToken);
        }

        foreach (var consumer in _consumers)
        {
            await consumer.DisposeAsync();
        }

        _consumers.Clear();
    }
}
