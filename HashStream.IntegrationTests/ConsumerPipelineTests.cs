using System.Text;
using HashStream.Contracts;
using HashStream.Processor;

namespace HashStream.IntegrationTests;

[Collection(PipelineCollection.Name)]
public sealed class ConsumerPipelineTests
{
    private static readonly TimeSpan _drainTimeout = TimeSpan.FromSeconds(30);
    private readonly PipelineFixture _fixture;

    public ConsumerPipelineTests(PipelineFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task EndToEnd_PublishedHashes_LandExactlyOnceWithMatchingCounts()
    {
        await _fixture.PurgeQueuesAsync();
        var day = new DateOnly(2032, 1, 10);
        var batch = TestBytes.Messages(seed: 801, count: 500, day);
        await _fixture.Publisher.PublishBatchAsync(batch, CancellationToken.None);

        var host = _fixture.CreateConsumerHost(new ProcessorOptions
        {
            ConsumerCount = 4,
            BatchSize = 100,
            FlushIntervalMilliseconds = 100,
            Prefetch = 100,
        });
        await host.StartAsync(CancellationToken.None);
        try
        {
            await Poll.UntilAsync(
                async () => await _fixture.CountForDateAsync(day) == 500,
                _drainTimeout,
                "500 hashes persisted");
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }

        Assert.Equal(500UL, await _fixture.CountForDateAsync(day));
        Assert.Equal(0u, await _fixture.QueueDepthAsync(MessagingNames.Queue));
        Assert.Equal(0u, await _fixture.QueueDepthAsync(MessagingNames.DeadLetterQueue));
    }

    [Fact]
    public async Task Idempotency_DuplicateDeliveries_CountExactlyOnce()
    {
        await _fixture.PurgeQueuesAsync();
        var day = new DateOnly(2032, 2, 15);
        var unique = TestBytes.Messages(seed: 802, count: 10, day);
        await _fixture.Publisher.PublishBatchAsync(unique, CancellationToken.None);
        await _fixture.Publisher.PublishBatchAsync(unique, CancellationToken.None);

        var host = _fixture.CreateConsumerHost(new ProcessorOptions
        {
            ConsumerCount = 2,
            BatchSize = 5,
            FlushIntervalMilliseconds = 100,
            Prefetch = 5,
        });
        await host.StartAsync(CancellationToken.None);
        try
        {
            await Poll.UntilAsync(
                async () => await _fixture.QueueDepthAsync(MessagingNames.Queue) == 0
                    && await _fixture.CountForDateAsync(day) >= 10,
                _drainTimeout,
                "duplicate batch fully consumed");
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }

        Assert.Equal(10UL, await _fixture.CountForDateAsync(day));
    }

    [Fact]
    public async Task PoisonMessage_DeadLetters_WithoutHarmingNeighbors()
    {
        await _fixture.PurgeQueuesAsync();
        var day = new DateOnly(2032, 3, 20);
        await _fixture.PublishRawAsync(Encoding.UTF8.GetBytes("this is not json"));
        await _fixture.Publisher.PublishBatchAsync(TestBytes.Messages(seed: 803, count: 20, day), CancellationToken.None);

        var host = _fixture.CreateConsumerHost(new ProcessorOptions
        {
            ConsumerCount = 2,
            BatchSize = 10,
            FlushIntervalMilliseconds = 100,
            Prefetch = 10,
        });
        await host.StartAsync(CancellationToken.None);
        try
        {
            await Poll.UntilAsync(
                async () => await _fixture.CountForDateAsync(day) == 20
                    && await _fixture.QueueDepthAsync(MessagingNames.DeadLetterQueue) == 1,
                _drainTimeout,
                "20 valid hashes persisted and 1 poison message dead-lettered");
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }

        Assert.Equal(0u, await _fixture.QueueDepthAsync(MessagingNames.Queue));
    }

    [Fact]
    public async Task IntervalFlush_TrickleBelowBatchSize_StillLands()
    {
        await _fixture.PurgeQueuesAsync();
        var day = new DateOnly(2032, 4, 25);
        await _fixture.Publisher.PublishBatchAsync(TestBytes.Messages(seed: 804, count: 5, day), CancellationToken.None);

        var host = _fixture.CreateConsumerHost(new ProcessorOptions
        {
            ConsumerCount = 1,
            BatchSize = 1000,
            FlushIntervalMilliseconds = 100,
            Prefetch = 1000,
        });
        await host.StartAsync(CancellationToken.None);
        try
        {
            await Poll.UntilAsync(
                async () => await _fixture.CountForDateAsync(day) == 5,
                _drainTimeout,
                "trickle flushed by interval");
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Shutdown_DrainsTheBufferBeforeClosing()
    {
        await _fixture.PurgeQueuesAsync();
        var day = new DateOnly(2032, 5, 30);
        await _fixture.Publisher.PublishBatchAsync(TestBytes.Messages(seed: 805, count: 25, day), CancellationToken.None);

        var host = _fixture.CreateConsumerHost(new ProcessorOptions
        {
            ConsumerCount = 1,
            BatchSize = 1000,
            FlushIntervalMilliseconds = 60000,
            Prefetch = 1000,
        });
        await host.StartAsync(CancellationToken.None);
        await Poll.UntilAsync(
            async () => await _fixture.QueueDepthAsync(MessagingNames.Queue) == 0,
            _drainTimeout,
            "all deliveries picked up into the buffer");
        Assert.Equal(0UL, await _fixture.CountForDateAsync(day));

        await host.StopAsync(CancellationToken.None);

        Assert.Equal(25UL, await _fixture.CountForDateAsync(day));
    }

    [Fact]
    public async Task ConsumerFleet_ExactlyFourConsumersAttachToTheQueue()
    {
        await _fixture.PurgeQueuesAsync();
        var host = _fixture.CreateConsumerHost(new ProcessorOptions());
        await host.StartAsync(CancellationToken.None);
        try
        {
            Assert.Equal(4u, await _fixture.ConsumerCountAsync(MessagingNames.Queue));
            Assert.Equal(4, host.RunningConsumers);
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }

        Assert.Equal(0u, await _fixture.ConsumerCountAsync(MessagingNames.Queue));
    }

}
