namespace HashStream.Api.Features.GenerateHashes;

public sealed class SpreadDateStrategy : IDateAssignmentStrategy
{
    private readonly TimeProvider _timeProvider;
    private readonly int _spreadDays;

    public SpreadDateStrategy(TimeProvider timeProvider, int spreadDays)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(spreadDays, 1);
        _timeProvider = timeProvider;
        _spreadDays = spreadDays;
    }

    public DateOnly NextDate()
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        return today.AddDays(-Random.Shared.Next(_spreadDays));
    }
}
