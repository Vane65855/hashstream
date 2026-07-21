using System.Text.Json;
using HashStream.Contracts;

namespace HashStream.UnitTests;

public sealed class WireContractTests
{
    private static readonly HashGeneratedV1 _sample = new(
        MessageId: Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff"),
        Sha1: "a9993e364706816aba3e25717850c26c9cd0d89d",
        Date: new DateOnly(2026, 7, 15));

    [Fact]
    public void Serialize_ProducesTheExactWireShape()
    {
        var json = JsonSerializer.Serialize(_sample, HashStreamJsonContext.Default.HashGeneratedV1);

        Assert.Equal(
            "{\"messageId\":\"6f9619ff-8b86-d011-b42d-00c04fc964ff\",\"sha1\":\"a9993e364706816aba3e25717850c26c9cd0d89d\",\"date\":\"2026-07-15\"}",
            json);
    }

    [Fact]
    public void Deserialize_RoundTripsExactly()
    {
        var json = JsonSerializer.Serialize(_sample, HashStreamJsonContext.Default.HashGeneratedV1);

        var roundTripped = JsonSerializer.Deserialize(json, HashStreamJsonContext.Default.HashGeneratedV1);

        Assert.Equal(_sample, roundTripped);
    }

    [Fact]
    public void Deserialize_UnknownFields_AreToleratedAndIgnored()
    {
        const string json = "{\"messageId\":\"6f9619ff-8b86-d011-b42d-00c04fc964ff\",\"sha1\":\"a9993e364706816aba3e25717850c26c9cd0d89d\",\"date\":\"2026-07-15\",\"futureField\":42}";

        var message = JsonSerializer.Deserialize(json, HashStreamJsonContext.Default.HashGeneratedV1);

        Assert.Equal(_sample, message);
    }

    [Fact]
    public void Deserialize_MalformedDate_Throws()
    {
        const string json = "{\"messageId\":\"6f9619ff-8b86-d011-b42d-00c04fc964ff\",\"sha1\":\"a9993e364706816aba3e25717850c26c9cd0d89d\",\"date\":\"not-a-date\"}";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, HashStreamJsonContext.Default.HashGeneratedV1));
    }
}
