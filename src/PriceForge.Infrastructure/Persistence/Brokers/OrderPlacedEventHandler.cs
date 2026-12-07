using System.Text.Json;
using Microsoft.Extensions.Logging;
using PriceForge.Application.Brokers;
using PriceForge.Application.Orders;
using PriceForge.Infrastructure.Analytics;

namespace PriceForge.Infrastructure.Persistence.Brokers;

public sealed class OrderPlacedEventHandler : IIntegrationEventHandler
{
    private readonly ILogger<OrderPlacedEventHandler> _logger;
    private readonly OrderAnalyticsBuffer _orderAnalyticsBuffer;
    public string EventType => IntegrationEventTypes.OrderPlaced;

    public OrderPlacedEventHandler(OrderAnalyticsBuffer orderAnalyticsBuffer, ILogger<OrderPlacedEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(orderAnalyticsBuffer);

        _logger = logger;
        _orderAnalyticsBuffer = orderAnalyticsBuffer;
    }

    public async Task HandleAsync(string message, CancellationToken ct)
    {
        OrderCreatedEvent orderCreatedEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(message)
                                              ?? throw new JsonException("Failed to deserialize OrderCreatedEvent");

        if (orderCreatedEvent.UserId == Guid.Empty || string.IsNullOrEmpty(orderCreatedEvent.Currency))
        {
            _logger.LogWarning("Старое сообщение id - {Id}", orderCreatedEvent.Id);

           return;
        }

        await _orderAnalyticsBuffer.WriteAsync(orderCreatedEvent, ct);
    }
}
