# Final Architecture Document

Chinese Auction system — evolved from a Phase 1 monolith into a microservices architecture across Phases 2–5. This document is the consolidated, course-ready summary; phase-by-phase detail lives in the other `docs/phase-*.md` files.

## 1. Final Diagram

```
                                   ┌─────────────┐
                 Client ─────────► │   Gateway   │  (public: :8090)
                                   │   (YARP)    │
                                   └──────┬──────┘
                                          │ routes by path
      ┌───────────┬───────────┬──────────┼───────────┬─────────────┬───────────┐
      ▼           ▼           ▼          ▼            ▼             ▼           ▼
 ┌─────────┐ ┌──────────┐ ┌─────────┐ ┌──────────┐ ┌────────────┐ ┌─────┐
 │Monolith │ │ProductCat │ │Inventory│ │OrderSvc  │ │Notification│ │ BFF │
 │  (api)  │ │ Service   │ │Service  │ │          │ │  Service   │ │     │
 │(writes) │ │x2, LB, Mongo│(SQL)   │ │(SQL)     │ │  (Mongo)   │ │     │
 └────┬────┘ └────┬──────┘ └────┬────┘ └────┬─────┘ └─────┬──────┘ └──┬──┘
      │           │              │           │             │           │
      │        Redis          RabbitMQ ◄────saga events───►│           │
      │        (cache)      OrderPlaced/InventoryReserved/          │
      │                     Rejected/OrderConfirmed/Cancelled        │
      │                                                               │
   SQL Server ◄──────────────────────────────────────────────────────┘
 (MechiraSinit, InventoryServiceDb, OrderServiceDb)

 All 7 app services → Seq (:5341) — structured logs, correlated by CorrelationId
```

Only the **Gateway** (`:8090`), **Seq** (`:5341`), and infra admin UIs (RabbitMQ `:15672`, plus direct DB/cache ports) are published to the host. Every application service is internal-only.

## 2. Services and Responsibilities

| Service | Responsibility | Writes? |
|---|---|---|
| Monolith (`api`) | Gift/Sponsor CRUD, ticket purchase (`Card`), atomic inventory decrement, Raffle draws, Auth | Yes — original Phase 1 flow, untouched |
| ProductCatalogService (×2) | Read-only Gift catalog, Redis cache-aside | No |
| InventoryService | Read-only ticket availability + saga-driven reservation (`OrderPlaced` → reserve/reject) | Yes (saga only) |
| OrderService | Saga entry point (`POST /api/orders`), order lifecycle (Pending→Confirmed/Cancelled) | Yes (saga only) |
| NotificationService | Saga sink — creates notification log entries (no real send) | Yes |
| Gateway | Routing + load balancing only, no business logic | No |
| BFF | Aggregates Order + Catalog + Inventory into one response | No |

## 3. Database-per-Service

| Service | Store | Notes |
|---|---|---|
| Monolith | SQL Server — `MechiraSinit` | Original Phase 1 database |
| ProductCatalogService | **MongoDB** — `ProductCatalogServiceDb` | Document model; `Attributes` dict varies per gift category |
| InventoryService | SQL Server — `InventoryServiceDb` | `InventoryItem` + `InventoryReservation` idempotency ledger |
| OrderService | SQL Server — `OrderServiceDb` | `Order` with `Status`/`Quantity`/`CorrelationId` |
| NotificationService | **MongoDB** — `NotificationDb` | `NotificationLog`, unique `(OrderId, Type)` index |

"Own database" = separate logical database on a shared SQL Server/MongoDB container — not yet separate physical instances (a deliberate, documented simplification; see ADR-002).

## 4. ADR Summary

- **ADR-001 (Split Monolith):** target services = ProductCatalog / Inventory / Order / Notification; domain mapping Product=Gift, Order=Card, Inventory=`AvailableTickets`.
- **ADR-002 (Database per Service):** each service should own its data eventually; shared-database period is an explicit, temporary transition state.
- **ADR-003 (Polyglot Persistence):** relational (SQL Server) for ACID-critical data (money/inventory decrement); document (MongoDB) for ProductCatalog (varying attributes per category, BASE-acceptable) and Notification (schema-flexible logs).
- **ADR-004 (Incremental Migration):** extraction order ProductCatalog → Inventory → Order → Notification, safest-first; monolith must remain working at every step (verified after every single change in this project).

## 5. Gateway vs. BFF Boundary

| | Gateway | BFF |
|---|---|---|
| Does | Path-based routing, round-robin load balancing across ProductCatalogService replicas, active health checks | Aggregates multiple downstream calls into one client-shaped response (`GET /bff/orders/{id}`) |
| Does not | Aggregation, business logic | Routing decisions, load balancing (delegates to the Gateway for ProductCatalogService) |
| Public? | Yes — the only public entry point | No — reachable only via the Gateway (`/bff/*`) |

## 6. Saga Flow (Choreography)

```
Client → OrderService: POST /api/orders → Order (Pending) → publish OrderPlaced
OrderPlaced → InventoryService: check stock
  enough    → decrement, publish InventoryReserved
  not enough → publish InventoryRejected
InventoryReserved/Rejected → OrderService: confirm/cancel Order → publish OrderConfirmed/OrderCancelled
OrderConfirmed/Cancelled → NotificationService: create notification log (no real send)
```

No central orchestrator — each service reacts to the previous event and publishes the next. Idempotency at every hop: InventoryService uses a reservation ledger keyed by `OrderId` (replays the stored outcome on redelivery instead of re-decrementing); OrderService guards on `Order.Status` (only transitions once out of `Pending`); NotificationService uses a unique Mongo index on `(OrderId, Type)`. Full detail: [`phase-4-messaging-saga-cache.md`](phase-4-messaging-saga-cache.md).

## 7. Redis Cache Strategy

Cache-aside in `ProductCatalogService.GiftDAL`: check Redis → HIT (log + return) or MISS (log + query MongoDB + populate cache). Cache is **shared** across both ProductCatalogService replicas (verified: replica 2 MISS, replica 1's next call HIT against the same value). **Invalidation strategy: 30-second TTL expiration**, chosen because ProductCatalogService has no write endpoint of its own to trigger write-based invalidation from (writes remain in the monolith, in a separate database that ProductCatalogService never reads). Response shape is unchanged — caching is invisible to API consumers.

## 8. Observability and CorrelationId Flow

- **Logging:** Serilog in every service, writing to console + rolling file + **Seq** (`http://localhost:5341`), the single aggregation point.
- **Health:** every app service has `GET /health`, wired into a real `docker-compose` healthcheck (`curl -f http://localhost:8080/health`); `docker compose ps` shows `(healthy)` per service.
- **Correlation ID:** minted (or reused, if the caller supplies `X-Correlation-Id`) at the Gateway, pushed into Serilog's `LogContext` by identical middleware in every service, and propagated on outgoing HTTP calls via a `CorrelationIdHandler` (BFF's 3 clients, OrderService's 1 client). Critically, `OrderService.PlaceOrder` uses the **incoming HTTP request's** id as the saga's `CorrelationId` (rather than minting a new one), so the same id threads continuously from the original client request through every RabbitMQ message (`OrderPlaced` → `InventoryReserved/Rejected` → `OrderConfirmed/Cancelled`) to NotificationService. One Seq query (`CorrelationId = '...'`) returns the entire journey — HTTP hops and broker hops alike. Full detail: [`phase-5-observability.md`](phase-5-observability.md).

## 9. What's Deliberately Not Done

- Write ownership (order creation *within* OrderService already exists via the saga; but Gift/Sponsor management and the monolith's own ticket-purchase path remain in the monolith) — moving those fully out needs the reservation/consistency strategy already designed, not just endpoints.
- Separate physical databases per service (currently separate logical DBs on shared containers).
- Bonus phases (CI/CD, Kafka comparison, orchestrated saga, Elasticsearch/Neo4j, Polly resilience, Grafana) — none attempted; optional per the course rubric.
