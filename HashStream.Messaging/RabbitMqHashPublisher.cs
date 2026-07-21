using System.Text.Json;
using HashStream.Contracts;
using RabbitMQ.Client;

namespace HashStream.Messaging;

public sealed class RabbitMqHashPublisher : IHashPublisher
{
    private readonly RabbitMqConnectionProvider _connectionProvider;

    public RabbitMqHashPublisher(RabbitMqConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<int> PublishBatchAsync(IReadOnlyList<HashGeneratedV1> batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Count == 0)
        {
            return 0;
        }

        var channel = await _connectionProvider.CreateConfirmChannelAsync(cancellationToken).ConfigureAwait(false);
        await using var channelGuard = channel.ConfigureAwait(false);

        var confirms = new List<Task>(batch.Count);
        foreach (var message in batch)
        {
            var properties = new BasicProperties
            {
                MessageId = message.MessageId.ToString(),
                Type = MessagingNames.MessageTypeV1,
                ContentType = MessagingNames.ContentType,
                Persistent = true,
            };
            var body = JsonSerializer.SerializeToUtf8Bytes(message, HashStreamJsonContext.Default.HashGeneratedV1);
            confirms.Add(channel.BasicPublishAsync(
                MessagingNames.Exchange,
                MessagingNames.RoutingKey,
                mandatory: false,
                properties,
                body,
                cancellationToken).AsTask());
        }

        await Task.WhenAll(confirms).ConfigureAwait(false);
        return batch.Count;
    }
}
