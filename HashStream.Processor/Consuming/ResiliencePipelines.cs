using System.Net.Sockets;
using MySqlConnector;
using Polly;
using Polly.Retry;
using RabbitMQ.Client.Exceptions;

namespace HashStream.Processor.Consuming;

internal static class ResiliencePipelines
{
    public static ResiliencePipeline TransientDb { get; } = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder()
                .Handle<MySqlException>(IsTransient)
                .Handle<TimeoutException>(),
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            Delay = TimeSpan.FromMilliseconds(200),
        })
        .Build();

    public static ResiliencePipeline Startup { get; } = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder()
                .Handle<MySqlException>()
                .Handle<BrokerUnreachableException>()
                .Handle<SocketException>()
                .Handle<TimeoutException>(),
            MaxRetryAttempts = 30,
            BackoffType = DelayBackoffType.Constant,
            Delay = TimeSpan.FromSeconds(2),
        })
        .Build();

    private static bool IsTransient(MySqlException exception)
        => exception.IsTransient || exception.ErrorCode == MySqlErrorCode.LockDeadlock;
}
