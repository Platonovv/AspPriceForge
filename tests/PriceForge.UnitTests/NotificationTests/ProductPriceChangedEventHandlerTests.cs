using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PriceForge.Application.Notifications;
using PriceForge.Application.Products;
using PriceForge.Domain.Common;
using PriceForge.Infrastructure.Persistence.Brokers;

namespace PriceForge.UnitTests.NotificationTests;

public class ProductPriceChangedEventHandlerTests
{
    [Fact]
    public async Task HandleAsync_OneChannelFails_OtherChannelsStillReceiveMessageAndNoThrow()
    {
        var failing = new FailingChannel();
        var working = new RecordingChannel();
        var handler = new ProductPriceChangedEventHandler([failing, working],
                                                          NullLogger<ProductPriceChangedEventHandler>.Instance);

        await handler.HandleAsync(Serialize(PriceChanged()), CancellationToken.None);

        var sent = Assert.Single(working.Messages);
        Assert.Equal("Цена изменилась", sent.Subject);
    }

    [Fact]
    public async Task HandleAsync_MessageContainsProductIdAndNewPrice()
    {
        var channel = new RecordingChannel();
        var handler = new ProductPriceChangedEventHandler([channel],
                                                          NullLogger<ProductPriceChangedEventHandler>.Instance);
        var priceChanged = PriceChanged();

        await handler.HandleAsync(Serialize(priceChanged), CancellationToken.None);

        var sent = Assert.Single(channel.Messages);
        Assert.Contains(priceChanged.ProductId.ToString(), sent.Message);
        Assert.Contains(priceChanged.NewPrice.ToString(), sent.Message);
    }

    private static ProductPriceChangedEvent PriceChanged() =>
        new(Guid.NewGuid(), Guid.NewGuid(), 150m, Currency.RUB, DateTime.UtcNow);

    private static string Serialize(ProductPriceChangedEvent priceChanged) => JsonSerializer.Serialize(priceChanged);

    private sealed record Sent(string Subject, string Message);

    private sealed class RecordingChannel : INotificationChannel
    {
        public List<Sent> Messages { get; } = [];

        public Task SendAsync(string subject, string message, CancellationToken ct)
        {
            Messages.Add(new Sent(subject, message));
            return Task.CompletedTask;
        }
    }

    private sealed class FailingChannel : INotificationChannel
    {
        public Task SendAsync(string subject, string message, CancellationToken ct) =>
            throw new InvalidOperationException("SignalR is down");
    }
}
