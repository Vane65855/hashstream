using System.Text.RegularExpressions;
using HashStream.Api.Features.GenerateHashes;

namespace HashStream.UnitTests;

public sealed partial class Sha1HashGeneratorTests
{
    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex LowercaseSha1Hex();

    [Fact]
    public void Generate_ReturnsExactly40LowercaseHexCharacters()
    {
        var generator = new Sha1HashGenerator();

        var hash = generator.Generate();

        Assert.Matches(LowercaseSha1Hex(), hash);
    }

    [Fact]
    public void Generate_ManyCalls_AllMatchTheContractFormat()
    {
        var generator = new Sha1HashGenerator();

        var hashes = Enumerable.Range(0, 1000).Select(_ => generator.Generate()).ToArray();

        Assert.All(hashes, hash => Assert.Matches(LowercaseSha1Hex(), hash));
    }

    [Fact]
    public void Generate_LargeSample_ProducesNoDuplicates()
    {
        var generator = new Sha1HashGenerator();

        var hashes = Enumerable.Range(0, 10000).Select(_ => generator.Generate()).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(10000, hashes.Count);
    }
}
