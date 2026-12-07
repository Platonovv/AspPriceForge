using ClickHouse.Client.Copy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PriceForge.Application.Orders;

namespace PriceForge.Infrastructure.Analytics;

public class ClickHouseOrderWriter : BackgroundService
{
    private readonly string _connectionString;
    private readonly OrderAnalyticsBuffer _buffer;
    private readonly ILogger<ClickHouseOrderWriter> _logger;

    private const int MaxBatchSize = 500;
    private const int BatchWindow = 2000;

    public ClickHouseOrderWriter(OrderAnalyticsBuffer buffer,
                                 IConfiguration configuration,
                                 ILogger<ClickHouseOrderWriter> logger)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(configuration);

        _logger = logger;
        _buffer = buffer;
        _connectionString = configuration.GetConnectionString("ClickHouse")
                            ?? throw new InvalidOperationException("Connection click house sting null");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ClickHouse Writer service started at {Time}", DateTime.UtcNow);

        while (await _buffer.Reader.WaitToReadAsync(stoppingToken))
        {
            try
            {
                await Task.Delay(BatchWindow, stoppingToken);

                var orderEventsToWriteList = new List<OrderCreatedEvent>();

                while (orderEventsToWriteList.Count < MaxBatchSize
                       && _buffer.Reader.TryRead(out OrderCreatedEvent? orderCreatedEvent))
                {
                    orderEventsToWriteList.Add(orderCreatedEvent);
                }

                await WriteBatchAsync(orderEventsToWriteList, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "ClickHouse failed at {Time}", DateTime.UtcNow);
            }
        }
    }

    private async Task WriteBatchAsync(List<OrderCreatedEvent> orderEventsToWriteList, CancellationToken ct)
    {
        using var copy = new ClickHouseBulkCopy(_connectionString)
        {
            DestinationTableName = "orders",
            BatchSize = orderEventsToWriteList.Count,
            ColumnNames =
            [
                "order_id", "user_id", "created_at", "items_count",
                "total", "total_discount_amount", "discount_percent", "currency"
            ]
        };

        await copy.InitAsync();

        IEnumerable<object[]> rows = orderEventsToWriteList.Select(e => new object[]
        {
            e.Id, e.UserId, e.OccurredAt, (uint)e.ItemsCount,
            e.Total, e.TotalDiscountAmount, e.DiscountPercent, e.Currency
        });

        await copy.WriteToServerAsync(rows, ct);

        _logger.LogInformation("Wrote {Count} orders to ClickHouse", orderEventsToWriteList.Count);
    }
}
