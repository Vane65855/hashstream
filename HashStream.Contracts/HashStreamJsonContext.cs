using System.Text.Json.Serialization;

namespace HashStream.Contracts;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(HashGeneratedV1))]
public sealed partial class HashStreamJsonContext : JsonSerializerContext;
