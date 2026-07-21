using HashStream.Contracts;
using HashStream.Persistence;

namespace HashStream.IntegrationTests;

internal static class TestBytes
{
    public static List<HashRow> Batch(int seed, int count, DateOnly date)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count).Select(_ => new HashRow(date, Digest(random))).ToList();
    }

    public static List<HashGeneratedV1> Messages(int seed, int count, DateOnly date)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count)
            .Select(_ => new HashGeneratedV1(NextGuid(random), Convert.ToHexString(Digest(random)).ToLowerInvariant(), date))
            .ToList();
    }

    private static Guid NextGuid(Random random)
    {
        var bytes = new byte[16];
        random.NextBytes(bytes);
        return new Guid(bytes);
    }

    public static byte[] Digest(Random random)
    {
        var bytes = new byte[20];
        random.NextBytes(bytes);
        return bytes;
    }
}
