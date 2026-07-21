using HashStream.Contracts;
using HashStream.Messaging;
using Microsoft.Extensions.Options;

namespace HashStream.Api.Features.GenerateHashes;

public sealed class ParallelBatchPublisher
{
    private readonly IHashPublisher _publisher;
    private readonly GenerationOptions _options;

    public ParallelBatchPublisher(IHashPublisher publisher, IOptions<GenerationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _publisher = publisher;
        _options = options.Value;
    }

    public async Task<int> PublishAllAsync(
        IReadOnlyList<IReadOnlyList<HashGeneratedV1>> batches,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batches);
        var published = 0;

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.PublisherParallelism,
            CancellationToken = cancellationToken,
        };

        await Parallel.ForEachAsync(batches, parallelOptions, async (batch, token) =>
        {
            var confirmed = await ResiliencePipelines.PublishRetry.ExecuteAsync(
                async retryToken => await _publisher.PublishBatchAsync(batch, retryToken),
                token);
            Interlocked.Add(ref published, confirmed);
        });

        return published;
    }
}
