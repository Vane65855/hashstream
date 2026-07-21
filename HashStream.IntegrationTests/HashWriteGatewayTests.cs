using HashStream.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace HashStream.IntegrationTests;

[Collection(MariaDbCollection.Name)]
public sealed class HashWriteGatewayTests
{
    private readonly MariaDbFixture _fixture;

    public HashWriteGatewayTests(MariaDbFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WriteBatchAsync_NewHashes_InsertsAllAndAdvancesDailyCount()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);
        var day = new DateOnly(2031, 1, 5);
        var batch = TestBytes.Batch(seed: 101, count: 50, day);

        var result = await gateway.WriteBatchAsync(batch, CancellationToken.None);

        Assert.Equal(50, result.Inserted);
        Assert.Equal(0, result.Duplicates);
        var counts = await new HashCountsQuery(_fixture.ConnectionFactory).GetDailyCountsAsync(CancellationToken.None);
        Assert.Equal(50UL, counts.Single(c => c.Date == day).Count);
    }

    [Fact]
    public async Task WriteBatchAsync_RedeliveredBatch_IsHarmlessNoOp()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);
        var day = new DateOnly(2031, 2, 10);
        var batch = TestBytes.Batch(seed: 202, count: 40, day);
        await gateway.WriteBatchAsync(batch, CancellationToken.None);

        var redelivery = await gateway.WriteBatchAsync(batch, CancellationToken.None);

        Assert.Equal(0, redelivery.Inserted);
        Assert.Equal(40, redelivery.Duplicates);
        var counts = await new HashCountsQuery(_fixture.ConnectionFactory).GetDailyCountsAsync(CancellationToken.None);
        Assert.Equal(40UL, counts.Single(c => c.Date == day).Count);
    }

    [Fact]
    public async Task WriteBatchAsync_PartialOverlap_CountsOnlyActuallyInsertedRows()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);
        var day = new DateOnly(2031, 3, 15);
        var first = TestBytes.Batch(seed: 303, count: 30, day);
        var overlapping = TestBytes.Batch(seed: 303, count: 45, day);
        await gateway.WriteBatchAsync(first, CancellationToken.None);

        var result = await gateway.WriteBatchAsync(overlapping, CancellationToken.None);

        Assert.Equal(15, result.Inserted);
        Assert.Equal(30, result.Duplicates);
        var counts = await new HashCountsQuery(_fixture.ConnectionFactory).GetDailyCountsAsync(CancellationToken.None);
        Assert.Equal(45UL, counts.Single(c => c.Date == day).Count);
    }

    [Fact]
    public async Task WriteBatchAsync_MultiDayBatch_GroupsCountsPerDay()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);
        var dayA = new DateOnly(2031, 4, 1);
        var dayB = new DateOnly(2031, 4, 2);
        var batch = TestBytes.Batch(seed: 404, count: 12, dayA)
            .Concat(TestBytes.Batch(seed: 405, count: 8, dayB))
            .ToList();

        var result = await gateway.WriteBatchAsync(batch, CancellationToken.None);

        Assert.Equal(20, result.Inserted);
        var counts = await new HashCountsQuery(_fixture.ConnectionFactory).GetDailyCountsAsync(CancellationToken.None);
        Assert.Equal(12UL, counts.Single(c => c.Date == dayA).Count);
        Assert.Equal(8UL, counts.Single(c => c.Date == dayB).Count);
    }

    [Fact]
    public async Task WriteBatchAsync_EmptyBatch_IsNoOp()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);

        var result = await gateway.WriteBatchAsync([], CancellationToken.None);

        Assert.Equal(0, result.Inserted);
        Assert.Equal(0, result.Duplicates);
    }

    [Fact]
    public async Task GetDailyCountsAsync_ReturnsDatesAscending()
    {
        var gateway = new HashWriteGateway(_fixture.ConnectionFactory);
        var later = new DateOnly(2031, 5, 20);
        var earlier = new DateOnly(2031, 5, 19);
        await gateway.WriteBatchAsync(TestBytes.Batch(seed: 506, count: 3, later), CancellationToken.None);
        await gateway.WriteBatchAsync(TestBytes.Batch(seed: 507, count: 3, earlier), CancellationToken.None);

        var counts = await new HashCountsQuery(_fixture.ConnectionFactory).GetDailyCountsAsync(CancellationToken.None);

        var dates = counts.Select(c => c.Date).ToArray();
        Assert.Equal(dates.Order(), dates);
    }

    [Fact]
    public async Task RunAsync_SecondMigrationRun_IsIdempotent()
    {
        var runner = new MigrationRunner(_fixture.DatabaseOptions, NullLogger<MigrationRunner>.Instance);

        await runner.RunAsync(CancellationToken.None);
        await runner.RunAsync(CancellationToken.None);
    }
}
