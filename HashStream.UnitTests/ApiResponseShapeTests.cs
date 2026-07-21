using System.Text.Json;
using HashStream.Api;
using HashStream.Api.Features.GenerateHashes;
using HashStream.Api.Features.GetHashCounts;

namespace HashStream.UnitTests;

public sealed class ApiResponseShapeTests
{
    [Fact]
    public void HashCountsResponse_SerializesToTheExactSampleShape()
    {
        var response = new HashCountsResponse(
        [
            new HashCountItem(new DateOnly(2022, 6, 25), 471255631UL),
            new HashCountItem(new DateOnly(2022, 6, 26), 822365413UL),
        ]);

        var json = JsonSerializer.Serialize(response, ApiJsonContext.Default.HashCountsResponse);

        Assert.Equal(
            "{\"hashes\":[{\"date\":\"2022-06-25\",\"count\":471255631},{\"date\":\"2022-06-26\",\"count\":822365413}]}",
            json);
    }

    [Fact]
    public void HashCountsResponse_EmptyDatabase_SerializesToEmptyArray()
    {
        var response = new HashCountsResponse([]);

        var json = JsonSerializer.Serialize(response, ApiJsonContext.Default.HashCountsResponse);

        Assert.Equal("{\"hashes\":[]}", json);
    }

    [Fact]
    public void GenerationResult_SerializesWithCamelCaseNames()
    {
        var result = new GenerationResult(Requested: 40000, Published: 40000, Batches: 40, ElapsedMs: 1234);

        var json = JsonSerializer.Serialize(result, ApiJsonContext.Default.GenerationResult);

        Assert.Equal("{\"requested\":40000,\"published\":40000,\"batches\":40,\"elapsedMs\":1234}", json);
    }
}
