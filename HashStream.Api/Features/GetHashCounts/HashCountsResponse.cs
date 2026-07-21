namespace HashStream.Api.Features.GetHashCounts;

public sealed record HashCountsResponse(IReadOnlyList<HashCountItem> Hashes);
