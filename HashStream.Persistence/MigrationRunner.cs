using Dapper;
using DbUp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace HashStream.Persistence;

public sealed class MigrationRunner
{
    private const string LockName = "hashstream_migrations";
    private const int LockTimeoutSeconds = 60;

    private readonly string _migrationsConnectionString;
    private readonly ILogger<MigrationRunner> _logger;

    public MigrationRunner(IOptions<DatabaseOptions> options, ILogger<MigrationRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _migrationsConnectionString = options.Value.MigrationsConnectionString;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var lockConnection = new MySqlConnection(_migrationsConnectionString);
        await using var lockConnectionGuard = lockConnection.ConfigureAwait(false);
        await lockConnection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var acquired = await lockConnection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT GET_LOCK(@name, @timeout)",
            new { name = LockName, timeout = LockTimeoutSeconds },
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        if (acquired != 1)
        {
            throw new TimeoutException($"Could not acquire migration lock '{LockName}' within {LockTimeoutSeconds} seconds.");
        }

        try
        {
            var upgrader = DeployChanges.To
                .MySqlDatabase(_migrationsConnectionString)
                .WithScriptsEmbeddedInAssembly(typeof(MigrationRunner).Assembly)
                .LogToNowhere()
                .Build();

            var result = upgrader.PerformUpgrade();
            if (!result.Successful)
            {
                throw new InvalidOperationException("Database migration failed.", result.Error);
            }

            var scriptsExecuted = result.Scripts.Count();
            _logger.LogInformation("Migrations complete: {ScriptsExecuted} script(s) applied", scriptsExecuted);
        }
        finally
        {
            await lockConnection.ExecuteAsync(new CommandDefinition(
                "SELECT RELEASE_LOCK(@name)",
                new { name = LockName },
                cancellationToken: CancellationToken.None)).ConfigureAwait(false);
        }
    }
}
