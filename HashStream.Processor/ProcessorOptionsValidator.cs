using Microsoft.Extensions.Options;

namespace HashStream.Processor;

public sealed class ProcessorOptionsValidator : IValidateOptions<ProcessorOptions>
{
    public ValidateOptionsResult Validate(string? name, ProcessorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Prefetch >= options.BatchSize
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"Prefetch ({options.Prefetch}) must be at least BatchSize ({options.BatchSize}); " +
                "otherwise the consumer starves its own flush trigger.");
    }
}
