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
- [ ] 10. Verify: build + tests pass; docker e2e smoke (register → login → open account → deposit → transfer → Redis hit → Kafka topic → ClickHouse count → GUI reports)

## Review

(to be filled in after implementation)
