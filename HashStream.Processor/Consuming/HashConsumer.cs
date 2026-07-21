using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using HashStream.Contracts;
using HashStream.Messaging;
using HashStream.Persistence;
using MySqlConnector;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace HashStream.Processor.Consuming;

internal sealed class HashConsumer : IAsyncDisposable
{
    private readonly int _index;
    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly HashWriteGateway _gateway;
    private readonly ProcessorOptions _options;
    private readonly ILogger _logger;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _mutex = new(1, 1);
    private readonly List<BufferedDelivery> _buffer = [];
    private readonly CancellationTokenSource _stopSource = new();

    private IChannel? _channel;
    private string? _consumerTag;
    private Task _flushLoop = Task.CompletedTask;

    public HashConsumer(
        int index,
        RabbitMqConnectionProvider connectionProvider,
        HashWriteGateway gateway,
        ProcessorOptions options,
        ILogger logger,
        TimeProvider timeProvider)
    {
        _index = index;
        _connectionProvider = connectionProvider;
        _gateway = gateway;
        _options = options;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public bool IsRunning => _channel is { IsOpen: true } && _consumerTag is not null;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _channel = await _connectionProvider.CreateConsumerChannelAsync((ushort)_options.Prefetch, cancellationToken);
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnReceivedAsync;
        _consumerTag = await _channel.BasicConsumeAsync(
            MessagingNames.Queue,
            autoAck: false,
            consumerTag: string.Create(CultureInfo.InvariantCulture, $"hashstream-consumer-{_index}"),
            noLocal: false,
            exclusive: false,
            arguments: null,
            consumer,
            cancellationToken);
        _flushLoop = FlushOnIntervalAsync(_stopSource.Token);
        ConsumerLog.ConsumerStarted(_logger, _index, _consumerTag);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopSource.CancelAsync();
        if (_channel is not null && _consumerTag is not null)
        {
            await _channel.BasicCancelAsync(_consumerTag, noWait: false, cancellationToken);
        }

        await _mutex.WaitAsync(cancellationToken);
        try
        {
            await FlushLockedAsync(cancellationToken);
        }
        finally
        {
            _mutex.Release();
        }

        await _flushLoop;
        _consumerTag = null;
        ConsumerLog.ConsumerStopped(_logger, _index);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        _mutex.Dispose();
        _stopSource.Dispose();
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        var buffered = false;
        try
        {
            if (!TryDecode(eventArgs, out var row, out var messageId))
            {
                await _channel!.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false, _stopSource.Token);
                ConsumerLog.DeadLettered(_logger, _index, messageId, "malformed payload or unknown contract");
                return;
            }

            await _mutex.WaitAsync(_stopSource.Token);
            try
            {
                _buffer.Add(new BufferedDelivery(eventArgs.DeliveryTag, row));
                buffered = true;
                if (_buffer.Count >= _options.BatchSize)
                {
                    await FlushLockedAsync(_stopSource.Token);
                }
            }
            finally
            {
                _mutex.Release();
            }
        }
        catch (OperationCanceledException)
        {
            ConsumerLog.ShutdownDuringDelivery(_logger, _index);
        }
        catch (Exception exception)
        {
            ConsumerLog.HandlerError(
                _logger,
                _index,
                eventArgs.DeliveryTag,
                buffered ? "batch left buffered for retry on the next trigger" : "delivery nacked to the dead-letter queue",
                exception);
            if (!buffered)
            {
                await _channel!.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false, CancellationToken.None);
            }
        }
    }

    private async Task FlushOnIntervalAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_options.FlushIntervalMilliseconds), _timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await _mutex.WaitAsync(cancellationToken);
                try
                {
                    await FlushLockedAsync(cancellationToken);
                }
                catch (Exception exception)
                {
                    ConsumerLog.FlushLoopError(_logger, _index, exception);
                }
                finally
                {
                    _mutex.Release();
                }
            }
        }
        catch (OperationCanceledException)
        {
            ConsumerLog.FlushLoopStopped(_logger, _index);
        }
    }

    private async Task FlushLockedAsync(CancellationToken cancellationToken)
    {
        if (_buffer.Count == 0)
        {
            return;
        }

        var deliveries = _buffer.ToArray();
        var rows = Array.ConvertAll(deliveries, delivery => delivery.Row);
        var stopwatch = Stopwatch.StartNew();

        BatchWriteResult result;
        try
        {
            result = await ResiliencePipelines.TransientDb.ExecuteAsync(
                async token => await _gateway.WriteBatchAsync(rows, token),
                cancellationToken);
        }
        catch (MySqlException exception)
        {
            await DegradeToPerMessageAsync(deliveries, exception, cancellationToken);
            return;
        }
        catch (TimeoutException exception)
        {
            await DegradeToPerMessageAsync(deliveries, exception, cancellationToken);
            return;
        }

        _buffer.Clear();
        await _channel!.BasicAckAsync(deliveries[^1].DeliveryTag, multiple: true, cancellationToken);
        ConsumerLog.BatchFlushed(_logger, _index, deliveries.Length, result.Inserted, result.Duplicates, stopwatch.ElapsedMilliseconds);
    }

    private async Task DegradeToPerMessageAsync(BufferedDelivery[] deliveries, Exception cause, CancellationToken cancellationToken)
    {
        _buffer.Clear();
        ConsumerLog.BatchDegrading(_logger, _index, deliveries.Length, cause);
        foreach (var delivery in deliveries)
        {
            string? failureReason = null;
            try
            {
                await ResiliencePipelines.TransientDb.ExecuteAsync(
                    async token => await _gateway.WriteBatchAsync([delivery.Row], token),
                    cancellationToken);
            }
            catch (MySqlException exception)
            {
                failureReason = exception.Message;
            }
            catch (TimeoutException exception)
            {
                failureReason = exception.Message;
            }

            if (failureReason is null)
            {
                await _channel!.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
            }
            else
            {
                await _channel!.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken);
                ConsumerLog.DeadLetteredDelivery(_logger, _index, delivery.DeliveryTag, failureReason);
            }
        }
    }

    private static bool TryDecode(BasicDeliverEventArgs eventArgs, out HashRow row, out string messageId)
    {
        row = default;
        messageId = eventArgs.BasicProperties.MessageId ?? "(none)";

        if (eventArgs.BasicProperties.Type != MessagingNames.MessageTypeV1)
        {
            return false;
        }

        try
        {
            var message = JsonSerializer.Deserialize(eventArgs.Body.Span, HashStreamJsonContext.Default.HashGeneratedV1);
            if (message is null || message.Sha1.Length != HashGeneratedV1.Sha1HexLength)
            {
                return false;
            }

            row = new HashRow(message.Date, Convert.FromHexString(message.Sha1));
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private readonly record struct BufferedDelivery(ulong DeliveryTag, HashRow Row);
}
