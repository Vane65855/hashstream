using Dapper;

namespace HashStream.Persistence;

public sealed class HashCountsQuery
{
    private readonly MySqlConnectionFactory _connectionFactory;

    public HashCountsQuery(MySqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<DailyHashCount>> GetDailyCountsAsync(CancellationToken cancellationToken)
    {
        var connection = await _connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var connectionGuard = connection.ConfigureAwait(false);

        var rows = await connection.QueryAsync<(DateTime Date, ulong Count)>(new CommandDefinition(
            "SELECT date, count FROM hash_daily_counts ORDER BY date",
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.Select(row => new DailyHashCount(DateOnly.FromDateTime(row.Date), row.Count)).ToArray();
    }
}
