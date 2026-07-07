# Phase 2: Current Architecture Summary

A snapshot of the system as it stands after the incremental Phase 2 extraction work so far. No application code is changed as part of this document.

## 1. Services Currently Running

- Monolith API (`project`)
- ProductCatalogService
- InventoryService
- OrderService
- NotificationService
- SQL Server (shared database container)

All six run together via `docker compose up`.

## 2. Ports

| Service | Port |
|---|---|
| Monolith | 8080 |
| ProductCatalogService | 8081 |
| InventoryService | 8083 |
| OrderService | 8084 |
| NotificationService | 8085 |

(SQL Server is exposed on `1433` for local dev access.)

## 3. What Each Service Currently Does

- **ProductCatalogService** — read-only Gifts catalog (`GET /api/gifts`, `GET /api/gifts/{id}`).
- **InventoryService** — read-only inventory visibility (`GET /api/inventory/{giftId}`) plus non-mutating availability validation (`POST /api/inventory/validate`), called by the monolith as a pre-check before purchase.
- **OrderService** — read-only Orders/Cards visibility (`GET /api/orders`, `GET /api/orders/{id}`).
- **NotificationService** — skeleton only; `/health` and Swagger, not wired into anything yet.
- **Monolith** — still owns the actual purchase flow end-to-end: creates `Card` records and performs the final, authoritative `AvailableTickets` decrement, in one atomic transaction, as it always has.

## 4. Current Transitional Limitations

- A shared SQL Server database is still used by the monolith, ProductCatalogService, InventoryService, and OrderService — no service owns its own data yet (per ADR-002, intentionally deferred).
- The monolith still owns all writes — Gift creation, Sponsor management, Card/ticket purchase, Raffle draws.
- Gift and Card endpoints still exist in the monolith, unchanged and unremoved, alongside their read-only counterparts in ProductCatalogService/OrderService.
- NotificationService is not wired into the purchase flow (or any flow) yet — it's a running skeleton with nothing to notify about.

## 5. Phase 2 Progress

The system now demonstrates:

- Multiple independently running, independently deployable services alongside the monolith.
- Docker Compose orchestration of the full multi-service stack with a single `docker compose up`.
- Real service-to-service communication (the monolith calling InventoryService's validation endpoint over HTTP).
- A documented set of architecture decisions (ADR-001 through ADR-004) guiding the extraction order and target state.
- An incremental migration approach where each step was independently built, tested, and verified without breaking the working monolith at any point.

## 6. Remaining Phase 2 Work

- Database-per-service — each service still reads the monolith's single database; this needs to change per ADR-002.
- Polyglot persistence — per ADR-003, different services may eventually use different storage technologies (e.g. a relational store for Orders, something else for Notifications).
- Notification persistence or MongoDB — NotificationService has no storage yet; if/when it needs to persist notification records, a store (e.g. MongoDB, per ADR-003) needs to be added.
- Further extraction of writes from the monolith — Gift creation, inventory decrement, and order/card creation are still monolith-owned; moving any of these requires the reservation/consistency strategy already outlined in [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md) before it's safe to do.
