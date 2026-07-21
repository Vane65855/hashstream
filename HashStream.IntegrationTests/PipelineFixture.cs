using HashStream.Contracts;
using HashStream.Messaging;
using HashStream.Persistence;
using HashStream.Processor;
using HashStream.Processor.Consuming;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Testcontainers.MariaDb;
using Testcontainers.RabbitMq;

namespace HashStream.IntegrationTests;

public sealed class PipelineFixture : IAsyncLifetime
{
    private readonly MariaDbContainer _mariaDb = new MariaDbBuilder("mariadb:11.4").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management").Build();

    public MySqlConnectionFactory ConnectionFactory { get; private set; } = null!;

    public IOptions<DatabaseOptions> DatabaseOptions { get; private set; } = null!;

    public IOptions<RabbitMqOptions> RabbitMqOptions { get; private set; } = null!;

    public RabbitMqConnectionProvider ConnectionProvider { get; private set; } = null!;

    public RabbitMqHashPublisher Publisher { get; private set; } = null!;

    public HashCountsQuery CountsQuery { get; private set; } = null!;

    public string MariaDbConnectionString => _mariaDb.GetConnectionString();

    public string RabbitMqHost => _rabbitMq.Hostname;

    public int RabbitMqPort => _rabbitMq.GetMappedPublicPort(5672);

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_mariaDb.StartAsync(), _rabbitMq.StartAsync());

        DatabaseOptions = Options.Create(new DatabaseOptions
        {
            ConnectionString = MariaDbConnectionString,
            MigrationsConnectionString = MariaDbConnectionString,
        });
        RabbitMqOptions = Options.Create(new RabbitMqOptions
        {
            Host = RabbitMqHost,
            Port = RabbitMqPort,
            User = "rabbitmq",
            Password = "rabbitmq",
            VirtualHost = "/",
        });

        ConnectionFactory = new MySqlConnectionFactory(DatabaseOptions);
        ConnectionProvider = new RabbitMqConnectionProvider(RabbitMqOptions);
        Publisher = new RabbitMqHashPublisher(ConnectionProvider);
        CountsQuery = new HashCountsQuery(ConnectionFactory);

        await new MigrationRunner(DatabaseOptions, NullLogger<MigrationRunner>.Instance).RunAsync(CancellationToken.None);
        await new TopologyInitializer(ConnectionProvider).DeclareAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await ConnectionProvider.DisposeAsync();
        await Task.WhenAll(_mariaDb.DisposeAsync().AsTask(), _rabbitMq.DisposeAsync().AsTask());
    }

    public ConsumerHostedService CreateConsumerHost(ProcessorOptions options) => new(
        ConnectionProvider,
        new TopologyInitializer(ConnectionProvider),
        new MigrationRunner(DatabaseOptions, NullLogger<MigrationRunner>.Instance),
        new HashWriteGateway(ConnectionFactory),
        Options.Create(options),
        NullLogger<ConsumerHostedService>.Instance,
        TimeProvider.System);

    public async Task<uint> QueueDepthAsync(string queue)
    {
        await using var channel = await ConnectionProvider.CreateChannelAsync(CancellationToken.None);
        var result = await channel.QueueDeclarePassiveAsync(queue, CancellationToken.None);
        return result.MessageCount;
    }

    public async Task<uint> ConsumerCountAsync(string queue)
    {
        await using var channel = await ConnectionProvider.CreateChannelAsync(CancellationToken.None);
        var result = await channel.QueueDeclarePassiveAsync(queue, CancellationToken.None);
        return result.ConsumerCount;
    }

    public async Task PurgeQueuesAsync()
    {
        await using var channel = await ConnectionProvider.CreateChannelAsync(CancellationToken.None);
        await channel.QueuePurgeAsync(MessagingNames.Queue, CancellationToken.None);
        await channel.QueuePurgeAsync(MessagingNames.DeadLetterQueue, CancellationToken.None);
    }

    public async Task PublishRawAsync(byte[] body)
    {
        await using var channel = await ConnectionProvider.CreateConfirmChannelAsync(CancellationToken.None);
        var properties = new BasicProperties
        {
            Type = MessagingNames.MessageTypeV1,
            ContentType = MessagingNames.ContentType,
            Persistent = true,
        };
        await channel.BasicPublishAsync(MessagingNames.Exchange, MessagingNames.RoutingKey, mandatory: false, properties, body, CancellationToken.None);
    }

    public async Task<ulong> CountForDateAsync(DateOnly date)
    {
        var counts = await CountsQuery.GetDailyCountsAsync(CancellationToken.None);
        return counts.Where(count => count.Date == date).Select(count => count.Count).SingleOrDefault();
    }
}
