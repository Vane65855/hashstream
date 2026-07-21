using System.Data;
using System.Globalization;
using Dapper;

namespace HashStream.Persistence;

public sealed class HashWriteGateway
{
    private const string UpsertDailyCountSql =
        "INSERT INTO hash_daily_counts (date, count) VALUES (@date, @affected) " +
        "ON DUPLICATE KEY UPDATE count = count + @affected";

    private readonly MySqlConnectionFactory _connectionFactory;

    public HashWriteGateway(MySqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<BatchWriteResult> WriteBatchAsync(IReadOnlyList<HashRow> batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Count == 0)
        {
            return new BatchWriteResult(0, 0);
        }

        var connection = await _connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var connectionGuard = connection.ConfigureAwait(false);
        var transaction = await connection
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);
        await using var transactionGuard = transaction.ConfigureAwait(false);

        var inserted = 0;
        foreach (var group in batch.GroupBy(row => row.Date).OrderBy(g => g.Key))
        {
            var rows = group.ToArray();
            var affected = await connection.ExecuteAsync(new CommandDefinition(
                BuildInsertSql(rows.Length),
                BuildInsertParameters(group.Key, rows),
                transaction,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

            if (affected > 0)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    UpsertDailyCountSql,
                    new { date = group.Key.ToDateTime(TimeOnly.MinValue), affected },
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }

            inserted += affected;
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new BatchWriteResult(inserted, batch.Count - inserted);
    }

    private static string BuildInsertSql(int rowCount)
    {
        var values = string.Join(", ", Enumerable.Range(0, rowCount)
            .Select(static i => string.Create(CultureInfo.InvariantCulture, $"(@date, @sha{i})")));
        return "INSERT IGNORE INTO hashes (date, sha1) VALUES " + values;
    }

    private static DynamicParameters BuildInsertParameters(DateOnly date, HashRow[] rows)
    {
        var parameters = new DynamicParameters();
        parameters.Add("date", date.ToDateTime(TimeOnly.MinValue));
        for (var i = 0; i < rows.Length; i++)
        {
            parameters.Add($"sha{i}", rows[i].Sha1);
        }

        return parameters;
    }
}
