namespace HashStream.Contracts;

public static class MessagingNames
{
    public const string Exchange = "hashes";

    public const string Queue = "hashes.generated";

    public const string RoutingKey = "hash.generated";

    public const string DeadLetterExchange = "hashes.dlx";

    public const string DeadLetterQueue = "hashes.generated.dlq";

    public const string MessageTypeV1 = "hash.generated.v1";

    public const string ContentType = "application/json";
}
