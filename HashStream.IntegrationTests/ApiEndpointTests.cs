using System.Globalization;
using System.Net;
using System.Text.Json;
using HashStream.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HashStream.IntegrationTests;

[Collection(PipelineCollection.Name)]
public sealed class ApiEndpointTests
{
    private readonly PipelineFixture _fixture;

    public ApiEndpointTests(PipelineFixture fixture)
    {
        _fixture = fixture;
    }

    private WebApplicationFactory<Program> CreateFactory(int hashCount) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RabbitMq:Host", _fixture.RabbitMqHost);
            builder.UseSetting("RabbitMq:Port", _fixture.RabbitMqPort.ToString(CultureInfo.InvariantCulture));
            builder.UseSetting("RabbitMq:User", "rabbitmq");
            builder.UseSetting("RabbitMq:Password", "rabbitmq");
            builder.UseSetting("Database:ConnectionString", _fixture.MariaDbConnectionString);
            builder.UseSetting("Database:MigrationsConnectionString", _fixture.MariaDbConnectionString);
            builder.UseSetting("Generation:HashCount", hashCount.ToString(CultureInfo.InvariantCulture));
            builder.UseSetting("Generation:PublishBatchSize", "100");
            builder.UseSetting("Generation:DateSpreadDays", "3");
        });

    [Fact]
    public async Task PostHashes_PublishesTheConfiguredCount_AndAnswers202()
    {
        await _fixture.PurgeQueuesAsync();
        using var factory = CreateFactory(hashCount: 300);
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/hashes", content: null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(300, body.RootElement.GetProperty("requested").GetInt32());
        Assert.Equal(300, body.RootElement.GetProperty("published").GetInt32());
        Assert.Equal(3, body.RootElement.GetProperty("batches").GetInt32());
        Assert.Equal(300u, await _fixture.QueueDepthAsync(MessagingNames.Queue));
        await _fixture.PurgeQueuesAsync();
    }

    [Fact]
    public async Task GetHashes_ReturnsTheContractShape_DatesAscending()
    {
        using var factory = CreateFactory(hashCount: 10);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/hashes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var hashes = body.RootElement.GetProperty("hashes");
        Assert.Equal(JsonValueKind.Array, hashes.ValueKind);
        var dates = hashes.EnumerateArray()
            .Select(item => DateOnly.ParseExact(item.GetProperty("date").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture))
            .ToArray();
        Assert.Equal(dates.Order(), dates);
        Assert.All(
            hashes.EnumerateArray(),
            item => Assert.True(item.GetProperty("count").GetUInt64() > 0UL));
    }

    [Fact]
    public async Task HealthReady_WithInfraUpAndSchemaMigrated_IsHealthy()
    {
        using var factory = CreateFactory(hashCount: 10);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HealthLive_AlwaysAnswersWhileTheProcessRuns()
    {
        using var factory = CreateFactory(hashCount: 10);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
