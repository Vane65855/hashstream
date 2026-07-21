using HashStream.Api;
using HashStream.Api.Features.GenerateHashes;
using HashStream.Api.Features.GetHashCounts;
using HashStream.Api.Health;
using HashStream.Messaging;
using HashStream.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddOptions<GenerationOptions>()
    .BindConfiguration(GenerationOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<RabbitMqOptions>()
    .BindConfiguration(RabbitMqOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RabbitMqConnectionProvider>();
builder.Services.AddSingleton<TopologyInitializer>();
builder.Services.AddSingleton<IHashPublisher, RabbitMqHashPublisher>();
builder.Services.AddSingleton<MySqlConnectionFactory>();
builder.Services.AddSingleton<HashCountsQuery>();
builder.Services.AddSingleton<Sha1HashGenerator>();
builder.Services.AddSingleton<BatchPartitioner>();
builder.Services.AddSingleton<ParallelBatchPublisher>();
builder.Services.AddSingleton<HashGenerationService>();
builder.Services.AddSingleton<IDateAssignmentStrategy>(provider =>
{
    var generation = provider.GetRequiredService<IOptions<GenerationOptions>>().Value;
    var timeProvider = provider.GetRequiredService<TimeProvider>();
    return generation.DateSpreadDays == 0
        ? new TodayDateStrategy(timeProvider)
        : new SpreadDateStrategy(timeProvider, generation.DateSpreadDays);
});
builder.Services.AddHostedService<StartupTopologyService>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BrokerUnavailableExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseSchemaHealthCheck>("mariadb")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq");

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var hashes = app.MapGroup("/hashes").WithTags("Hashes");
GenerateHashesEndpoint.Map(hashes);
GetHashCountsEndpoint.Map(hashes);

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.Run();

public partial class Program;
