using PriceForge.Domain.Common;

namespace PriceForge.Application.Orders;

public sealed record OrderCreatedEvent
(
    Guid Id,
    Guid UserId,
    DateTime OccurredAt,
    int ItemsCount,
    decimal Total,
    decimal TotalDiscountAmount,
    decimal DiscountPercent,
    string Currency
);
