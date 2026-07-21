namespace HashStream.Api.Features.GenerateHashes;

public sealed class TodayDateStrategy : IDateAssignmentStrategy
{
    private readonly TimeProvider _timeProvider;

    public TodayDateStrategy(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public DateOnly NextDate() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
}
