CREATE TABLE orders
(
    order_id              UUID,
    user_id               UUID,
    created_at            DateTime64(3,'UTC'),
    items_count           UInt32,
    total                 Decimal(10, 2),
    total_discount_amount Decimal(10, 2),
    discount_percent      Decimal(5, 2),
    currency              LowCardinality(String)

) ENGINE = MergeTree
PARTITION BY toYYYYMM(created_at)
ORDER BY (currency, toDate(created_at));
