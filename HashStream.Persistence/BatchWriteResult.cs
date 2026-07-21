namespace HashStream.Persistence;

public readonly record struct BatchWriteResult(int Inserted, int Duplicates);
