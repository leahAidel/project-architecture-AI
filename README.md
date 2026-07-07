# Chinese Auction — Monolith to Microservices

A .NET 8 Chinese Auction system, evolved incrementally from a single monolith (Phase 1) into a microservices architecture with an API Gateway, BFF, load balancing, async messaging/saga, Redis caching, and centralized observability (Phases 2–5).

## Quick Start

```bash
docker compose up
```

That's it — one command builds and starts everything: 5 application services (+2 ProductCatalogService replicas), the Gateway, the BFF, SQL Server, MongoDB, RabbitMQ, Redis, and Seq. First run takes a few minutes to build images and pull the infra images. Once running, `docker compose ps` should show every app/infra service as `(healthy)`.

## Public Entry Points

Only these ports are meant to be hit from outside Docker — every other service is internal-only, reachable solely through the Gateway:

| URL | What |
|---|---|
| `http://localhost:8090` | **Gateway** — the single entry point for all API traffic (`/api/gift`, `/api/gifts`, `/api/inventory`, `/api/orders`, `/api/notifications`, `/bff/*`) |
| `http://localhost:5341` | **Seq** — aggregated structured logs from all 7 services (no login — demo mode) |
| `http://localhost:15672` | **RabbitMQ management UI** (guest/guest) — inspect queues/exchanges for the saga |
| `http://localhost:1433` | SQL Server (sa / `YourStrong!Passw0rd123`) — direct DB inspection |
| `http://localhost:27017` | MongoDB — direct DB inspection (ProductCatalog + Notification data) |
| `http://localhost:6379` | Redis — direct cache inspection |

Everything else (`api`, `productcatalog1/2`, `inventoryservice`, `orderservice`, `notificationservice`, `bff`) is deliberately **not** published to the host — that's the point of the Gateway.

## Demo Commands

```bash
# Browse the catalog (load-balanced across 2 replicas — watch X-Served-By alternate)
curl -s -D - -o /dev/null http://localhost:8090/api/gifts | grep -i x-served-by

# Place an order (successful path) — copy the X-Correlation-Id from the response
curl -i -X POST http://localhost:8090/api/orders -H "Content-Type: application/json" \
  -d '{"userId":2,"giftId":1,"quantity":1}'

# Place an order that will be rejected (compensation path)
curl -i -X POST http://localhost:8090/api/orders -H "Content-Type: application/json" \
  -d '{"userId":2,"giftId":1,"quantity":9999}'

# Check an order's final status
curl -s http://localhost:8090/api/orders/{id}

# BFF aggregated Order Details (Order + Catalog + Inventory in one call)
curl -s http://localhost:8090/bff/orders/{id}

# Notifications created by the saga
curl -s http://localhost:8090/api/notifications
```

Then open Seq (`http://localhost:5341`), paste the `X-Correlation-Id` you copied, and filter: `CorrelationId = 'paste-here'` — the full cross-service trace for that one order appears.

## Architecture at a Glance

```
Client → Gateway (8090) ──┬→ monolith (writes: Gift/Sponsor/Card/Raffle/Auth)
                           ├→ ProductCatalogService ×2 (read, MongoDB, Redis cache-aside)
                           ├→ InventoryService (read + saga reservation, SQL Server)
                           ├→ OrderService (saga entry point, SQL Server)
                           ├→ NotificationService (saga sink, MongoDB)
                           └→ BFF (aggregates Order+Catalog+Inventory)

OrderService --OrderPlaced--> RabbitMQ --> InventoryService --InventoryReserved/Rejected--> RabbitMQ --> OrderService --OrderConfirmed/Cancelled--> RabbitMQ --> NotificationService

All 7 services --logs--> Seq (http://localhost:5341)
```

See [`docs/final-architecture.md`](docs/final-architecture.md) for the full picture.

## Documentation Index

**Final deliverables:**
- [`docs/final-architecture.md`](docs/final-architecture.md) — consolidated architecture document (services, databases, ADR summary, saga, cache, observability)
- [`docs/demo-evidence.md`](docs/demo-evidence.md) — exact screenshots/logs to capture for submission
- [`docs/presentation-outline.md`](docs/presentation-outline.md) — 10-minute presentation outline

**Architecture Decision Records:**
- [ADR-001 — Split Monolith](docs/adr/ADR-001-Split-Monolith.md)
- [ADR-002 — Database per Service](docs/adr/ADR-002-Database-Per-Service.md)
- [ADR-003 — Polyglot Persistence](docs/adr/ADR-003-Polyglot-Persistence.md)
- [ADR-004 — Incremental Migration Strategy](docs/adr/ADR-004-Incremental-Migration.md)

**Phase-by-phase docs** (chronological record of how the system got here):
- [Phase 1 — Monolith Baseline](docs/phase-1-monolith-baseline.md)
- [Phase 2 — Final Summary](docs/phase-2-final-summary.md) (see `docs/phase-2-*.md` for the individual steps: service boundaries, database-per-service, polyglot persistence, course audit)
- [Phase 3 — Gateway, BFF & Load Balancing](docs/phase-3-gateway-bff.md)
- [Phase 4 — Messaging, Saga & Cache](docs/phase-4-messaging-saga-cache.md)
- [Phase 5 — Observability](docs/phase-5-observability.md)

## Troubleshooting

- **Port already in use (8000/8082/etc.):** this machine had unrelated local services squatting on some common ports during development (an Apache instance on 8000, a Node process on 8082). The Gateway is intentionally mapped to **8090** for this reason. If `docker compose up` fails with a port bind error, check what else is listening on that port (`netstat -ano` on Windows) and either stop it or remap the port in `docker-compose.yml`.
- **A service shows `unhealthy` right after startup:** healthchecks have a `start_period` grace window (15–20s) before failures count — give it a moment. If it's still unhealthy after ~1 minute, check `docker compose logs <service>`.
- **`docker compose ps` doesn't show `seq` as healthy:** this is expected — `seq` has no healthcheck configured (it's not a startup dependency for anything; Serilog's Seq sink retries on its own). As long as `docker compose ps` shows it `Up`, it's fine; confirm via `http://localhost:5341`.
- **First saga message seems slow / a transient error appears right after `docker compose up`:** RabbitMQ/SQL Server/Mongo need a few seconds past "healthy" to fully warm up; this is normal for cold-start, not a bug.
- **Rebuilding after a code change:** `docker compose build <service>` then `docker compose up -d <service>` — no need to tear down the whole stack.
- **Full reset (wipes all data):** `docker compose down -v`.
