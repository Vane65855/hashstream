using System.ComponentModel.DataAnnotations;

namespace HashStream.Processor;

public sealed class ProcessorOptions
{
    public const string SectionName = "Processor";

    [Range(1, 32)]
    public int ConsumerCount { get; init; } = 4;

    [Range(1, 10_000)]
    public int BatchSize { get; init; } = 200;

    [Range(1, 60_000)]
    public int FlushIntervalMilliseconds { get; init; } = 250;

    [Range(1, 65_535)]
    public int Prefetch { get; init; } = 200;
}
