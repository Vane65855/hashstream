using Microsoft.AspNetCore.Http.HttpResults;

namespace HashStream.Api.Features.GenerateHashes;

public static class GenerateHashesEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", HandleAsync)
            .WithSummary("Generate and publish a batch of random SHA1 hashes")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Accepted<GenerationResult>> HandleAsync(HashGenerationService service, CancellationToken cancellationToken)
    {
        var result = await service.GenerateAndPublishAsync(cancellationToken);
        return TypedResults.Accepted((string?)null, result);
    }
}
