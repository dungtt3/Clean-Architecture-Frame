-- ClickHouse read-side schema.
-- Pipeline: MSSQL (CDC) -> Debezium -> Kafka topic banking.BankingDb.dbo.Transactions
--           -> Kafka engine table -> materialized view -> transactions (MergeTree).
-- Debezium is configured with the ExtractNewRecordState SMT and
-- decimal.handling.mode=double / time.precision.mode=connect, so messages are flat JSON:
--   {"Id":"...","AccountId":"...","Type":0,"Amount":100.0,"BalanceAfter":100.0,
--    "Description":"...","CorrelationId":"...","CreatedAtUtc":1735689600000}

CREATE DATABASE IF NOT EXISTS banking;

CREATE TABLE IF NOT EXISTS banking.transactions
(
    Id            String,
    AccountId     String,
    Type          Int32,
    TypeName      String,
    Amount        Float64,
    BalanceAfter  Float64,
    Description   String,
    CorrelationId String,
    CreatedAt     DateTime64(3, 'UTC')
)
ENGINE = MergeTree
ORDER BY (CreatedAt, AccountId);

CREATE TABLE IF NOT EXISTS banking.kafka_transactions
(
    Id            String,
    AccountId     String,
    Type          Int32,
    Amount        Float64,
    BalanceAfter  Float64,
    Description   Nullable(String),
    CorrelationId String,
    CreatedAtUtc  Int64
)
ENGINE = Kafka
SETTINGS kafka_broker_list = 'kafka:9092',
         kafka_topic_list = 'banking.BankingDb.dbo.Transactions',
         kafka_group_name = 'clickhouse-transactions',
         kafka_format = 'JSONEachRow',
         kafka_num_consumers = 1,
         kafka_skip_broken_messages = 100,
         input_format_skip_unknown_fields = 1;

CREATE MATERIALIZED VIEW IF NOT EXISTS banking.transactions_mv
TO banking.transactions AS
SELECT
    Id,
    AccountId,
    Type,
    transform(Type, [0, 1, 2, 3], ['Deposit', 'Withdrawal', 'TransferIn', 'TransferOut'], 'Unknown') AS TypeName,
    Amount,
    BalanceAfter,
    ifNull(Description, '') AS Description,
    CorrelationId,
    toDateTime64(CreatedAtUtc / 1000.0, 3, 'UTC') AS CreatedAt
FROM banking.kafka_transactions;
