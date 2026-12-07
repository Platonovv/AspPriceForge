using System.Threading.Channels;
using PriceForge.Application.Orders;

namespace PriceForge.Infrastructure.Analytics;

public sealed class OrderAnalyticsBuffer
{
    private readonly Channel<OrderCreatedEvent> _channel;

    public ChannelReader<OrderCreatedEvent> Reader => _channel.Reader;

    public OrderAnalyticsBuffer()
    {
        _channel = Channel.CreateBounded<OrderCreatedEvent>(
            new BoundedChannelOptions(1000) {FullMode = BoundedChannelFullMode.Wait, SingleReader = true});
    }

    public async Task WriteAsync(OrderCreatedEvent createdEvent, CancellationToken cancellationToken)
    {
        await _channel.Writer.WriteAsync(createdEvent, cancellationToken);
    }
}
