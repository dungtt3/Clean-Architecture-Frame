# Clean Architecture Banking Demo

A reference ASP.NET Core (.NET 10) solution demonstrating **Clean Architecture** with a small banking domain, wired to a realistic polyglot infrastructure:

| Concern | Technology |
|---|---|
| Write database (accounts, transactions, users) | **MSSQL** via EF Core |
| Document store (customer profiles / KYC) | **MongoDB** |
| CQRS | **MediatR** commands/queries + pipeline behaviors |
| Validation | **FluentValidation** (validation pipeline behavior) |
| Query caching | **Redis** (caching pipeline behavior + prefix invalidation) |
| Change data capture → read database | **Debezium** (SQL Server CDC) → **Kafka** → **ClickHouse** |
| Integration events | **Kafka** producer (`TransferCompletedEvent`) |
| AuthN/AuthZ | **JWT** bearer tokens (BCrypt password hashing, role claims) |
| GUI | **ASP.NET Core MVC** (cookie session wrapping the JWT) |

## Architecture

```mermaid
flowchart LR
    subgraph Clients
        MVC[Banking.Web<br/>MVC GUI :5016]
        SW[Swagger UI]
    end

    subgraph API["Banking.WebApi :5124"]
        C[Controllers] --> M[MediatR pipeline<br/>Logging → Validation → Caching]
        M --> H[Command/Query handlers]
    end

    MVC -- "HTTP + JWT" --> C
    SW --> C

    H -- "EF Core (writes + queries)" --> SQL[(MSSQL<br/>BankingDb)]
    H -- "profiles" --> MG[(MongoDB)]
    M -- "cache hit/miss" --> R[(Redis)]
    H -- "TransferCompletedEvent" --> K[[Kafka]]

    SQL -- "CDC" --> DBZ[Debezium<br/>Connect]
    DBZ -- "banking.BankingDb.dbo.Transactions" --> K
    K -- "Kafka engine + MV" --> CH[(ClickHouse<br/>read DB)]
    CH -- "report queries" --> H
```

**Layering** (dependencies point inward only):

```
src/
  Banking.Domain          entities, enums, domain rules (no dependencies)
  Banking.Application     CQRS features, validators, behaviors, interfaces
  Banking.Infrastructure  EF Core, Mongo, Redis, Kafka, ClickHouse, JWT implementations
  Banking.WebApi          REST API (composition root)
  Banking.Web             MVC GUI (talks to the API over HTTP only)
tests/
  Banking.UnitTests       domain, validator, and handler tests
```

## Prerequisites

- .NET SDK 10.x
- Docker Desktop

## Run it

```powershell
# 1. Start infrastructure + migrations + CDC + Debezium connector (one shot)
.\scripts\setup.ps1

# 2. Start the API (Swagger at http://localhost:5124/swagger)
dotnet run --project src/Banking.WebApi

# 3. In another terminal: start the GUI (http://localhost:5016)
dotnet run --project src/Banking.Web
```

Then in the GUI: **Register → open an account → deposit → transfer → Reports**.

The Reports page is served from ClickHouse; rows appear a few seconds after a transaction commits (CDC poll interval + Kafka engine flush).

## Demo flow through the stack

1. `POST /api/accounts/{id}/transfer` → `TransferCommand`.
2. `ValidationBehavior` runs `TransferCommandValidator` (FluentValidation).
3. Handler loads both accounts (EF Core), calls `Account.TransferTo` (domain rules: currency match, sufficient funds), saves **both legs atomically** in one SQL transaction.
4. Handler invalidates the Redis cache prefixes for both accounts and publishes `TransferCompletedEvent` to the Kafka topic `banking.events`.
5. SQL Server CDC records the new `Transactions` rows; Debezium streams them (flattened by `ExtractNewRecordState`) to `banking.BankingDb.dbo.Transactions`.
6. The ClickHouse Kafka-engine table consumes the topic; a materialized view lands rows in the `banking.transactions` MergeTree table.
7. `GET /api/reports/transaction-stats` aggregates in ClickHouse.
8. Reads such as `GET /api/accounts/{id}` implement `ICacheableQuery` — the second call is a Redis **cache HIT** (watch the API logs).

## Poking at the pipeline

```powershell
# Kafka: watch the CDC topic
docker exec banking-kafka /opt/kafka/bin/kafka-console-consumer.sh `
  --bootstrap-server localhost:9092 --topic banking.BankingDb.dbo.Transactions --from-beginning

# ClickHouse: count synced rows
docker exec banking-clickhouse clickhouse-client -q "SELECT count() FROM banking.transactions"

# Debezium: connector status
Invoke-RestMethod http://localhost:8083/connectors/banking-mssql-connector/status

# Redis: see cached query keys
docker exec banking-redis redis-cli --scan
```

## Production notes (deliberately simplified here)

- JWT signing key, SA password, etc. live in `appsettings.json` — use a secret store in real projects.
- Migrations run on API startup — use a deploy pipeline step instead.
- Kafka publishing is fire-and-forget after the DB commit — use the transactional outbox pattern for guaranteed delivery.
- No optimistic concurrency on `Account` — add a `rowversion` token for concurrent balance updates.
- ClickHouse table is append-only; connector restarts with `snapshot.mode=initial` can re-deliver rows — use `ReplacingMergeTree` + `FINAL` or exactly-once sinks if that matters.
