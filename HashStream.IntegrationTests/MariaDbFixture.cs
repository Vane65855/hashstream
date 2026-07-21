using HashStream.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Testcontainers.MariaDb;

namespace HashStream.IntegrationTests;

public sealed class MariaDbFixture : IAsyncLifetime
{
    private readonly MariaDbContainer _container = new MariaDbBuilder("mariadb:11.4").Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public MySqlConnectionFactory ConnectionFactory { get; private set; } = null!;

    public IOptions<DatabaseOptions> DatabaseOptions { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();
        DatabaseOptions = Options.Create(new DatabaseOptions
        {
            ConnectionString = ConnectionString,
            MigrationsConnectionString = ConnectionString,
        });

        var runner = new MigrationRunner(DatabaseOptions, NullLogger<MigrationRunner>.Instance);
        await runner.RunAsync(CancellationToken.None);
        ConnectionFactory = new MySqlConnectionFactory(DatabaseOptions);
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
