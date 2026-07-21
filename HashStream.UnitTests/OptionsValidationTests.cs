using System.ComponentModel.DataAnnotations;
using HashStream.Api.Features.GenerateHashes;
using HashStream.Processor;

namespace HashStream.UnitTests;

public sealed class OptionsValidationTests
{
    private static bool IsValid(object options)
        => Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true);

    [Fact]
    public void ProcessorOptionsValidator_PrefetchBelowBatchSize_Fails()
    {
        var validator = new ProcessorOptionsValidator();
        var options = new ProcessorOptions { BatchSize = 200, Prefetch = 100 };

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void ProcessorOptionsValidator_PrefetchAtLeastBatchSize_Succeeds()
    {
        var validator = new ProcessorOptionsValidator();
        var options = new ProcessorOptions { BatchSize = 200, Prefetch = 200 };

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ProcessorOptions_ConsumerCountOutOfRange_FailsAnnotationValidation()
    {
        var options = new ProcessorOptions { ConsumerCount = 33 };

        Assert.False(IsValid(options));
    }

    [Fact]
    public void ProcessorOptions_SpecificationDefaults_AreValid()
    {
        var options = new ProcessorOptions();

        Assert.True(IsValid(options));
        Assert.Equal(4, options.ConsumerCount);
    }

    [Fact]
    public void GenerationOptions_SpecificationDefaults_AreValid()
    {
        var options = new GenerationOptions();

        Assert.True(IsValid(options));
        Assert.Equal(40000, options.HashCount);
        Assert.Equal(4, options.PublisherParallelism);
    }

    [Fact]
    public void GenerationOptions_ZeroHashCount_FailsAnnotationValidation()
    {
        var options = new GenerationOptions { HashCount = 0 };

        Assert.False(IsValid(options));
    }

    [Fact]
    public void GenerationOptions_DateSpreadBeyondAYear_FailsAnnotationValidation()
    {
        var options = new GenerationOptions { DateSpreadDays = 366 };

        Assert.False(IsValid(options));
    }
}
