using PriceForge.Application.Orders;
using PriceForge.Infrastructure.Analytics;

namespace PriceForge.UnitTests.AnalyticsTests;

public class OrderAnalyticsBufferTests
{
    [Fact]
    public async Task WriteAsync_KeepsOrderOfEvents()
    {
        var buffer = new OrderAnalyticsBuffer();
        var first = Order();
        var second = Order();

        await buffer.WriteAsync(first, CancellationToken.None);
        await buffer.WriteAsync(second, CancellationToken.None);

        Assert.True(buffer.Reader.TryRead(out var read1));
        Assert.True(buffer.Reader.TryRead(out var read2));
        Assert.Equal(first, read1);
        Assert.Equal(second, read2);
    }

    [Fact]
    public async Task WriteAsync_WhenFull_WaitsInsteadOfDropping()
    {
        var buffer = new OrderAnalyticsBuffer();
        for (int i = 0; i < 1000; i++)
        {
            await buffer.WriteAsync(Order(), CancellationToken.None);
        }

        var overflow = Order();
        Task pending = buffer.WriteAsync(overflow, CancellationToken.None);

        Assert.False(pending.IsCompleted);

        Assert.True(buffer.Reader.TryRead(out _));
        await pending.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(pending.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task WriteAsync_WhenFullAndCancelled_Throws()
    {
        var buffer = new OrderAnalyticsBuffer();
        for (int i = 0; i < 1000; i++)
        {
            await buffer.WriteAsync(Order(), CancellationToken.None);
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => buffer.WriteAsync(Order(), cts.Token));
    }

    private static OrderCreatedEvent Order() =>
        new(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, 1, 100m, 0m, 0m, "RUB");
}
