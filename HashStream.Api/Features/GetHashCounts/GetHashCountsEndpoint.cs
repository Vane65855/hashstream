using HashStream.Persistence;

namespace HashStream.Api.Features.GetHashCounts;

public static class GetHashCountsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", HandleAsync)
            .WithSummary("Get hash counts grouped by day");
    }

    private static async Task<HashCountsResponse> HandleAsync(HashCountsQuery query, CancellationToken cancellationToken)
    {
        var counts = await query.GetDailyCountsAsync(cancellationToken);
        var items = counts.Select(count => new HashCountItem(count.Date, count.Count)).ToArray();
        return new HashCountsResponse(items);
    }
}
