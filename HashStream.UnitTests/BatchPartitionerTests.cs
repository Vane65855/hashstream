using HashStream.Api.Features.GenerateHashes;

namespace HashStream.UnitTests;

public sealed class BatchPartitionerTests
{
    private readonly BatchPartitioner _partitioner = new();

    [Fact]
    public void Partition_ExactMultiple_ProducesEqualBatches()
    {
        var items = Enumerable.Range(0, 10).ToArray();

        var batches = _partitioner.Partition(items, 5);

        Assert.Equal(2, batches.Count);
        Assert.All(batches, batch => Assert.Equal(5, batch.Count));
    }

    [Fact]
    public void Partition_WithRemainder_LastBatchHoldsTheRest()
    {
        var items = Enumerable.Range(0, 10).ToArray();

        var batches = _partitioner.Partition(items, 4);

        Assert.Equal(3, batches.Count);
        Assert.Equal(4, batches[0].Count);
        Assert.Equal(4, batches[1].Count);
        Assert.Equal(2, batches[2].Count);
    }

    [Fact]
    public void Partition_EmptyInput_ProducesNoBatches()
    {
        var batches = _partitioner.Partition(Array.Empty<int>(), 4);

        Assert.Empty(batches);
    }

    [Fact]
    public void Partition_BatchLargerThanInput_ProducesSingleBatch()
    {
        var items = Enumerable.Range(0, 3).ToArray();

        var batches = _partitioner.Partition(items, 100);

        var batch = Assert.Single(batches);
        Assert.Equal(3, batch.Count);
    }

    [Fact]
    public void Partition_PreservesOrderAndLosesNothing()
    {
        var items = Enumerable.Range(0, 40000).ToArray();

        var batches = _partitioner.Partition(items, 1000);

        Assert.Equal(40, batches.Count);
        Assert.Equal(items, batches.SelectMany(batch => batch));
    }
}
