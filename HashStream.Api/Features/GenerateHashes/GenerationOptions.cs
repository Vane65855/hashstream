using System.ComponentModel.DataAnnotations;

namespace HashStream.Api.Features.GenerateHashes;

public sealed class GenerationOptions
{
    public const string SectionName = "Generation";

    [Range(1, 10_000_000)]
    public int HashCount { get; init; } = 40_000;

    [Range(1, 100_000)]
    public int PublishBatchSize { get; init; } = 1000;

    [Range(1, 32)]
    public int PublisherParallelism { get; init; } = 4;

    [Range(0, 365)]
    public int DateSpreadDays { get; init; } = 7;
}
