using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace HashStream.Api.Features.GenerateHashes;

public sealed class Sha1HashGenerator
{
    private const int RandomInputBytes = 32;

    [SuppressMessage(
        "Security",
        "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "SHA1 is the data format the specification mandates for the generated payload; it is not used as a security control anywhere in this system.")]
    public string Generate()
    {
        Span<byte> input = stackalloc byte[RandomInputBytes];
        RandomNumberGenerator.Fill(input);
        Span<byte> digest = stackalloc byte[SHA1.HashSizeInBytes];
        SHA1.HashData(input, digest);
        return Convert.ToHexString(digest).ToLowerInvariant();
    }
}
