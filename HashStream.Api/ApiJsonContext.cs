using System.Text.Json.Serialization;
using HashStream.Api.Features.GenerateHashes;
using HashStream.Api.Features.GetHashCounts;

namespace HashStream.Api;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GenerationResult))]
[JsonSerializable(typeof(HashCountsResponse))]
public sealed partial class ApiJsonContext : JsonSerializerContext;
