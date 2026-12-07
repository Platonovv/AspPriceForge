using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PriceForge.Application.Orders;
using PriceForge.Infrastructure.Analytics;
using PriceForge.Infrastructure.Persistence.Brokers;

namespace PriceForge.UnitTests.AnalyticsTests;

public class OrderPlacedEventHandlerTests
{
    private readonly OrderAnalyticsBuffer _buffer = new();
    private readonly OrderPlacedEventHandler _handler;

    public OrderPlacedEventHandlerTests()
    {
        _handler = new OrderPlacedEventHandler(_buffer, NullLogger<OrderPlacedEventHandler>.Instance);
    }

    [Fact]
    public void EventType_IsOrderPlaced()
    {
        Assert.Equal("order.placed", _handler.EventType);
    }

    [Fact]
    public async Task HandleAsync_ValidOrder_PutsSameEventIntoBuffer()
    {
        var orderPlaced = ValidOrder();

        await _handler.HandleAsync(JsonSerializer.Serialize(orderPlaced), CancellationToken.None);

        Assert.True(_buffer.Reader.TryRead(out var buffered));
        Assert.Equal(orderPlaced, buffered);
        Assert.False(_buffer.Reader.TryRead(out _));
    }

    [Fact]
    public async Task HandleAsync_OldFormatWithoutUserAndCurrency_SkipsWithoutThrowing()
    {
        string oldFormat = JsonSerializer.Serialize(new { Id = Guid.NewGuid(), OccurredAt = DateTime.UtcNow });

        await _handler.HandleAsync(oldFormat, CancellationToken.None);

        Assert.False(_buffer.Reader.TryRead(out _));
    }

    [Fact]
    public async Task HandleAsync_EmptyCurrency_Skips()
    {
        var withoutCurrency = ValidOrder() with { Currency = "" };

        await _handler.HandleAsync(JsonSerializer.Serialize(withoutCurrency), CancellationToken.None);

        Assert.False(_buffer.Reader.TryRead(out _));
    }

    [Fact]
    public async Task HandleAsync_NotJson_ThrowsJsonExceptionForDeadLetter()
    {
        await Assert.ThrowsAnyAsync<JsonException>(() => _handler.HandleAsync("not json", CancellationToken.None));
    }

    private static OrderCreatedEvent ValidOrder() =>
        new(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, 2, 1500.50m, 0m, 0m, "RUB");
}
