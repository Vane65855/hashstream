namespace HashStream.Contracts;

public sealed record HashGeneratedV1(Guid MessageId, string Sha1, DateOnly Date)
{
    public const int Sha1HexLength = 40;
}
