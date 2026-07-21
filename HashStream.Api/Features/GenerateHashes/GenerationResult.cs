namespace HashStream.Api.Features.GenerateHashes;

public sealed record GenerationResult(int Requested, int Published, int Batches, long ElapsedMs);
