using HashStream.Messaging;
using Microsoft.Extensions.Options;
using Testcontainers.RabbitMq;

namespace HashStream.IntegrationTests;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:4-management").Build();

    public RabbitMqConnectionProvider ConnectionProvider { get; private set; } = null!;

    public IOptions<RabbitMqOptions> RabbitMqOptions { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        RabbitMqOptions = Options.Create(new RabbitMqOptions
        {
            Host = _container.Hostname,
            Port = _container.GetMappedPublicPort(5672),
            User = "rabbitmq",
            Password = "rabbitmq",
            VirtualHost = "/",
        });

        ConnectionProvider = new RabbitMqConnectionProvider(RabbitMqOptions);
        await new TopologyInitializer(ConnectionProvider).DeclareAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await ConnectionProvider.DisposeAsync();
        await _container.DisposeAsync();
    }
}
