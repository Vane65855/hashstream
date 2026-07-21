using HashStream.Contracts;
using HashStream.Messaging;

namespace HashStream.IntegrationTests;

[Collection(RabbitMqCollection.Name)]
public sealed class RabbitMqHashPublisherTests
{
    private readonly RabbitMqFixture _fixture;

    public RabbitMqHashPublisherTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task DeclareAsync_RunTwice_IsIdempotent()
    {
        var initializer = new TopologyInitializer(_fixture.ConnectionProvider);

        await initializer.DeclareAsync(CancellationToken.None);
        await initializer.DeclareAsync(CancellationToken.None);
    }

    [Fact]
    public async Task PublishBatchAsync_PublishesOneMessagePerHash()
    {
        await PurgeQueueAsync();
        var publisher = new RabbitMqHashPublisher(_fixture.ConnectionProvider);
        var batch = TestBytes.Messages(seed: 601, count: 250, new DateOnly(2031, 6, 1));

        var confirmed = await publisher.PublishBatchAsync(batch, CancellationToken.None);

        Assert.Equal(250, confirmed);
        Assert.Equal(250u, await GetQueueDepthAsync());
    }

    [Fact]
    public async Task PublishBatchAsync_EmptyBatch_PublishesNothing()
    {
        await PurgeQueueAsync();
        var publisher = new RabbitMqHashPublisher(_fixture.ConnectionProvider);

        var confirmed = await publisher.PublishBatchAsync([], CancellationToken.None);

        Assert.Equal(0, confirmed);
        Assert.Equal(0u, await GetQueueDepthAsync());
    }

    [Fact]
    public async Task PublishBatchAsync_ConcurrentBatches_AllArrive()
    {
        await PurgeQueueAsync();
        var publisher = new RabbitMqHashPublisher(_fixture.ConnectionProvider);
        var batches = Enumerable.Range(0, 4).Select(i => TestBytes.Messages(seed: 700 + i, count: 100, new DateOnly(2031, 6, 1))).ToArray();

        await Task.WhenAll(batches.Select(b => publisher.PublishBatchAsync(b, CancellationToken.None)));

        Assert.Equal(400u, await GetQueueDepthAsync());
    }

    private async Task PurgeQueueAsync()
    {
        await using var channel = await _fixture.ConnectionProvider.CreateChannelAsync(CancellationToken.None);
        await channel.QueuePurgeAsync(MessagingNames.Queue, CancellationToken.None);
    }

    private async Task<uint> GetQueueDepthAsync()
    {
        await using var channel = await _fixture.ConnectionProvider.CreateChannelAsync(CancellationToken.None);
        var queue = await channel.QueueDeclarePassiveAsync(MessagingNames.Queue, CancellationToken.None);
        return queue.MessageCount;
    }
}
