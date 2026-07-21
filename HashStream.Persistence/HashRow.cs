namespace HashStream.Persistence;

public readonly record struct HashRow(DateOnly Date, byte[] Sha1);
