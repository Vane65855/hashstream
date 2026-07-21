using System.Diagnostics;
using HashStream.Contracts;
using Microsoft.Extensions.Options;

namespace HashStream.Api.Features.GenerateHashes;

public sealed class HashGenerationService
{
    private readonly Sha1HashGenerator _generator;
    private readonly IDateAssignmentStrategy _dateStrategy;
    private readonly BatchPartitioner _partitioner;
    private readonly ParallelBatchPublisher _publisher;
    private readonly GenerationOptions _options;

    public HashGenerationService(
        Sha1HashGenerator generator,
        IDateAssignmentStrategy dateStrategy,
        BatchPartitioner partitioner,
        ParallelBatchPublisher publisher,
        IOptions<GenerationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _generator = generator;
        _dateStrategy = dateStrategy;
        _partitioner = partitioner;
        _publisher = publisher;
        _options = options.Value;
    }

    public async Task<GenerationResult> GenerateAndPublishAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var messages = new HashGeneratedV1[_options.HashCount];
        for (var i = 0; i < messages.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            messages[i] = new HashGeneratedV1(Guid.NewGuid(), _generator.Generate(), _dateStrategy.NextDate());
        }

        var batches = _partitioner.Partition(messages, _options.PublishBatchSize);
        var published = await _publisher.PublishAllAsync(batches, cancellationToken);

        return new GenerationResult(_options.HashCount, published, batches.Count, stopwatch.ElapsedMilliseconds);
    }
}
