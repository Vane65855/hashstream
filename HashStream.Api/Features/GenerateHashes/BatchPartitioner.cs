namespace HashStream.Api.Features.GenerateHashes;

public sealed class BatchPartitioner
{
    public IReadOnlyList<IReadOnlyList<T>> Partition<T>(IReadOnlyList<T> items, int batchSize)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);

        return items.Chunk(batchSize).ToArray();
    }
}
