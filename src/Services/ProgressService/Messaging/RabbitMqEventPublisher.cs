using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Contracts.Events;

internal sealed class RabbitMqEventPublisher : IEventPublisher
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(IOptions<RabbitMqOptions> options, ILogger<RabbitMqEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishCourseCompletedAsync(CourseCompletedEvent @event, CancellationToken cancellationToken)
    {
        var connectionFactory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        try
        {
            await using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(
                exchange: _options.Exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var payload = JsonSerializer.SerializeToUtf8Bytes(@event);

            await channel.BasicPublishAsync(
                exchange: _options.Exchange,
                routingKey: _options.RoutingKey,
                mandatory: false,
                body: payload,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Event {EventId} published to exchange {Exchange} with routing key {RoutingKey}.",
                @event.EventId,
                _options.Exchange,
                _options.RoutingKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "RabbitMQ is unavailable at {Host}:{Port}. Event {EventId} was not delivered. Error: {ErrorMessage}",
                _options.HostName,
                _options.Port,
                @event.EventId,
                ex.Message);
        }
    }
}
