namespace HashStream.Persistence;

public readonly record struct DailyHashCount(DateOnly Date, ulong Count);
