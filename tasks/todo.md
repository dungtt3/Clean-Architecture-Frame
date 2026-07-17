# Clean Architecture Banking Example — Implementation Plan

Plan reference: `~/.claude/plans/spicy-meandering-pond.md`

## Tasks

- [x] 1. Scaffold solution + projects + references (`dotnet new`)
- [x] 2. Domain entities/enums/events (Banking.Domain)
- [x] 3. Application layer: interfaces, CQRS features, FluentValidation validators, MediatR behaviors
- [x] 4. Infrastructure: EF Core (SQL Server) + migration, Mongo repo, Redis cache, JWT/BCrypt, Kafka producer, ClickHouse reader, DI
- [x] 5. WebApi: controllers, JWT auth, Swagger, exception middleware
- [x] 6. docker/: compose (sqlserver, mongo, redis, kafka, debezium, clickhouse) + CDC/connector/ClickHouse init + setup script
- [x] 7. Banking.Web MVC GUI: login flow, accounts/customers CRUD, transfer, reports page
- [x] 8. Unit tests: validators + Transfer/Deposit handlers (20 passing)
- [x] 9. README: run instructions + mermaid architecture diagram
- [x] 10. Verify: build + tests pass; docker e2e smoke (register → login → open account → deposit → transfer → Redis hit → Kafka topic → ClickHouse count → GUI reports)

## Review

**Delivered** (commit `5f58226` + infra fixes): 6-project Clean Architecture solution (Domain / Application / Infrastructure / WebApi / Web MVC / UnitTests), full docker stack, 20 passing unit tests.

**E2E verified on 2026-07-17:**
- Register/login (JWT), profile saved to MongoDB, two accounts opened, deposit + transfer via API.
- FluentValidation rejected negative amounts (400); domain rule rejected overdraft (400).
- Redis: `Cache MISS` then `Cache HIT` for the same account query in API logs.
- Kafka: `banking.events` got `TransferCompletedEvent`; Debezium created `banking.BankingDb.dbo.Transactions`/`.Accounts` CDC topics (connector RUNNING).
- ClickHouse: 3 rows synced (Deposit/TransferOut/TransferIn) and `/api/reports/transaction-stats` aggregates them.
- MVC GUI: form login → dashboard lists both accounts; Reports page renders ClickHouse data; Profile page renders Mongo data.

**Issues hit & fixed during verification:**
1. PS 5.1 turned sqlcmd's stderr into terminating errors under `$ErrorActionPreference=Stop` → setup.ps1 now polls via `cmd /c`.
2. Local MSSQLSERVER service owns host port 1433 → container remapped to `localhost,14333`.
3. ClickHouse `default` user refused remote login → dedicated `banking`/`clickhouse123` user via container env.
