using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts.Events;

internal sealed class CourseCompletedConsumer : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly NotificationStore _notificationStore;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<CourseCompletedConsumer> _logger;

    public CourseCompletedConsumer(
        IOptions<RabbitMqOptions> options,
        NotificationStore notificationStore,
        IHubContext<NotificationHub> hubContext,
        ILogger<CourseCompletedConsumer> logger)
    {
        _options = options.Value;
        _notificationStore = notificationStore;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connectionFactory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await connectionFactory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.ExchangeDeclareAsync(
                    exchange: _options.Exchange,
                    type: ExchangeType.Topic,
                    durable: true,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: _options.Queue,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.QueueBindAsync(
                    queue: _options.Queue,
                    exchange: _options.Exchange,
                    routingKey: _options.RoutingKey,
                    arguments: null,
                    cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, eventArgs) =>
                {
                    try
                    {
                        var courseCompletedEvent = JsonSerializer.Deserialize<CourseCompletedEvent>(eventArgs.Body.Span);

                        if (courseCompletedEvent is not null)
                        {
                            var notification = NotificationMessage.FromEvent(courseCompletedEvent);
                            _notificationStore.Add(notification);

                            await _hubContext.Clients.All.SendAsync("courseCompleted", notification, CancellationToken.None);

                            _logger.LogInformation(
                                "Notification sent for EventId={EventId}, StudentId={StudentId}, CourseId={CourseId}.",
                                notification.EventId,
                                notification.StudentId,
                                notification.CourseId);
                        }

                        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to process message with DeliveryTag={DeliveryTag}.", eventArgs.DeliveryTag);
                        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    }
                };

                await channel.BasicConsumeAsync(
                    queue: _options.Queue,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                _logger.LogInformation("Notification consumer started and waiting for messages.");
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Cannot connect to RabbitMQ at {Host}:{Port}. Retrying in 5 seconds. Error: {ErrorMessage}",
                    _options.HostName,
                    _options.Port,
                    ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
