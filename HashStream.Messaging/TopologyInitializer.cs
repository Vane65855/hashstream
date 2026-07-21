using HashStream.Contracts;
using RabbitMQ.Client;

namespace HashStream.Messaging;

public sealed class TopologyInitializer
{
    private readonly RabbitMqConnectionProvider _connectionProvider;

    public TopologyInitializer(RabbitMqConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task DeclareAsync(CancellationToken cancellationToken)
    {
        var channel = await _connectionProvider.CreateChannelAsync(cancellationToken).ConfigureAwait(false);
        await using var channelGuard = channel.ConfigureAwait(false);

        await channel.ExchangeDeclareAsync(
            MessagingNames.Exchange,
            ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await channel.ExchangeDeclareAsync(
            MessagingNames.DeadLetterExchange,
            ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await channel.QueueDeclareAsync(
            MessagingNames.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await channel.QueueBindAsync(
            MessagingNames.DeadLetterQueue,
            MessagingNames.DeadLetterExchange,
            routingKey: string.Empty,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var queueArguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = MessagingNames.DeadLetterExchange,
        };
        await channel.QueueDeclareAsync(
            MessagingNames.Queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            queueArguments,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await channel.QueueBindAsync(
            MessagingNames.Queue,
            MessagingNames.Exchange,
            MessagingNames.RoutingKey,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}
