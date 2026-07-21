namespace HashStream.Processor.Consuming;

internal static partial class ConsumerLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information,
        Message = "Consumer {ConsumerIndex} started with tag {ConsumerTag}")]
    public static partial void ConsumerStarted(ILogger logger, int consumerIndex, string consumerTag);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information,
        Message = "Consumer {ConsumerIndex} flushed {BatchSize} message(s): {AffectedRows} inserted, {DuplicateCount} duplicate(s) in {ElapsedMs} ms")]
    public static partial void BatchFlushed(ILogger logger, int consumerIndex, int batchSize, int affectedRows, int duplicateCount, long elapsedMs);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning,
        Message = "Consumer {ConsumerIndex} batch of {BatchSize} failed after retries; degrading to per-message writes to isolate the offender")]
    public static partial void BatchDegrading(ILogger logger, int consumerIndex, int batchSize, Exception exception);

    [LoggerMessage(EventId = 4, Level = LogLevel.Error,
        Message = "Consumer {ConsumerIndex} dead-lettered message {MessageId}: {Reason}")]
    public static partial void DeadLettered(ILogger logger, int consumerIndex, string messageId, string reason);

    [LoggerMessage(EventId = 5, Level = LogLevel.Error,
        Message = "Consumer {ConsumerIndex} interval flush failed; buffered messages retry on the next trigger")]
    public static partial void FlushLoopError(ILogger logger, int consumerIndex, Exception exception);

    [LoggerMessage(EventId = 6, Level = LogLevel.Information,
        Message = "Consumer {ConsumerIndex} stopped after draining its buffer")]
    public static partial void ConsumerStopped(ILogger logger, int consumerIndex);

    [LoggerMessage(EventId = 7, Level = LogLevel.Error,
        Message = "Consumer {ConsumerIndex} handler failed on delivery {DeliveryTag}: {Decision}")]
    public static partial void HandlerError(ILogger logger, int consumerIndex, ulong deliveryTag, string decision, Exception exception);

    [LoggerMessage(EventId = 8, Level = LogLevel.Debug,
        Message = "Consumer {ConsumerIndex} observed shutdown mid-delivery; unacknowledged messages will redeliver")]
    public static partial void ShutdownDuringDelivery(ILogger logger, int consumerIndex);

    [LoggerMessage(EventId = 9, Level = LogLevel.Information,
        Message = "Started {ConsumerCount} consumer(s) on queue {Queue}")]
    public static partial void FleetStarted(ILogger logger, int consumerCount, string queue);

    [LoggerMessage(EventId = 10, Level = LogLevel.Debug,
        Message = "Consumer {ConsumerIndex} interval flush loop stopped for shutdown")]
    public static partial void FlushLoopStopped(ILogger logger, int consumerIndex);

    [LoggerMessage(EventId = 11, Level = LogLevel.Error,
        Message = "Consumer {ConsumerIndex} dead-lettered delivery {DeliveryTag}: {Reason}")]
    public static partial void DeadLetteredDelivery(ILogger logger, int consumerIndex, ulong deliveryTag, string reason);
}
