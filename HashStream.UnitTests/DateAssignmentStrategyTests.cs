using HashStream.Api.Features.GenerateHashes;

namespace HashStream.UnitTests;

public sealed class DateAssignmentStrategyTests
{
    private static readonly FixedTimeProvider _midJuly = new(new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly _today = new(2026, 7, 15);

    [Fact]
    public void TodayDateStrategy_ReturnsUtcToday()
    {
        var strategy = new TodayDateStrategy(_midJuly);

        Assert.Equal(_today, strategy.NextDate());
    }

    [Fact]
    public void SpreadDateStrategy_AllDatesWithinTheConfiguredWindow()
    {
        var strategy = new SpreadDateStrategy(_midJuly, spreadDays: 7);
        var oldest = _today.AddDays(-6);

        var dates = Enumerable.Range(0, 1000).Select(_ => strategy.NextDate()).ToArray();

        Assert.All(dates, date => Assert.InRange(date, oldest, _today));
    }

    [Fact]
    public void SpreadDateStrategy_SpreadOfOne_AlwaysToday()
    {
        var strategy = new SpreadDateStrategy(_midJuly, spreadDays: 1);

        var dates = Enumerable.Range(0, 100).Select(_ => strategy.NextDate()).ToArray();

        Assert.All(dates, date => Assert.Equal(_today, date));
    }

    [Fact]
    public void SpreadDateStrategy_SpreadBelowOne_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpreadDateStrategy(_midJuly, spreadDays: 0));
    }
}
