using HashStream.Messaging;
using HashStream.Persistence;
using HashStream.Processor;
using HashStream.Processor.Consuming;
using HashStream.Processor.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddOptions<ProcessorOptions>()
    .BindConfiguration(ProcessorOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ProcessorOptions>, ProcessorOptionsValidator>();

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
builder.Services.AddSingleton<MySqlConnectionFactory>();
builder.Services.AddSingleton<HashWriteGateway>();
builder.Services.AddSingleton<MigrationRunner>();
builder.Services.AddSingleton<ConsumerHostedService>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<ConsumerHostedService>());

builder.Services.AddHealthChecks()
    .AddCheck<MariaDbHealthCheck>("mariadb")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq")
    .AddCheck<ConsumersHealthCheck>("consumers");

var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.Run();
