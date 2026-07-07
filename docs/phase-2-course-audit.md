# Phase 2: Course Requirements Audit & Deliverable Summary

Concise, rubric-oriented summary of Phase 2 (Task 2.1–2.4) as actually implemented, following the audit performed against the course requirements.

## 1. Architecture Summary

The Phase 1 monolith remains the sole owner of writes (Gift/Sponsor management, ticket purchase, inventory decrement, raffle draws). Four additional services run alongside it, each with independent data ownership for reads:

```
Client → Monolith (writes + own reads) ──HTTP──> InventoryService (validate pre-check)
       → ProductCatalogService (reads, MongoDB)
       → InventoryService (reads, SQL Server)
       → OrderService (reads, SQL Server)
       → NotificationService (MongoDB, not yet wired to events)
```

All five run together via one root `docker-compose.yml`.

## 2. Service Ownership Table

| Service | Owns (Writes) | Owns (Reads) | Status |
|---|---|---|---|
| Monolith | Gifts, Sponsors, Cards, Users, Raffles | same | Full CRUD + purchase transaction |
| ProductCatalogService | — | Gift catalog | Read-only |
| InventoryService | — | Ticket availability | Read-only + non-mutating validation |
| OrderService | — | Order/ticket visibility | Read-only |
| NotificationService | Notification logs | Notification logs | Read/write, but isolated (no event triggers yet) |

## 3. Database-per-Service Table

| Service | Database | Technology | Notes |
|---|---|---|---|
| Monolith | `MechiraSinit` | SQL Server | Original Phase 1 database, unchanged |
| ProductCatalogService | `ProductCatalogServiceDb` | **MongoDB** | Migrated from SQL Server this step — see Section 5 |
| InventoryService | `InventoryServiceDb` | SQL Server | Own logical DB, own `InventoryItem` table |
| OrderService | `OrderServiceDb` | SQL Server | Own logical DB, own `Order` table (`GiftName` snapshot) |
| NotificationService | `NotificationDb` | MongoDB | Own logical DB from the start |

No service reads another service's database directly. "Own database" currently means a separate logical database (SQL Server services share one container; Mongo services share one container) — not yet separate physical instances. This is a deliberate, documented simplification (see [phase-2-database-per-service-plan.md](phase-2-database-per-service-plan.md)).

## 4. Polyglot Persistence Decisions

Full ACID/BASE/CAP-vocabulary justification lives in [ADR-003](adr/ADR-003-Polyglot-Persistence.md). Summary:

- **ProductCatalogService → MongoDB (document).** A gift catalog has varying attributes per category (Vacation needs Destination/Nights, Furniture needs Material/Warranty). Modeled as an `Attributes` dictionary per `Gift` document — no schema migration needed to add a new category's fields. BASE/eventual consistency is acceptable for catalog browsing.
- **OrderService, InventoryService, Monolith → SQL Server (relational).** Purchases and inventory decrement need ACID — atomicity across Card creation + ticket decrement is the whole point of the Phase 1 atomicity fix. OrderService was kept relational specifically so future order-creation there inherits the same guarantee.
- **NotificationService → MongoDB (document).** Notification logs are schema-flexible, append-mostly, no joins needed.
- **Second NoSQL family:** intentionally deferred to Phase 4 (Redis, key-value, cache-aside on ProductCatalogService reads) rather than added prematurely now — see [phase-2-final-summary.md](phase-2-final-summary.md) Section 8.

## 5. What Was Missing, and What Was Just Implemented

**Audit finding:** ProductCatalogService was still on SQL Server (`ProductCatalogServiceDb`), not the document database the course explicitly names for it (Task 2.3: *"ProductCatalogService → a document database (e.g., MongoDB)"*). Everything else in Phase 2 was already compliant.

**Implemented this step:** migrated ProductCatalogService from EF Core/SQL Server to MongoDB.Driver, using the same connection pattern already proven in NotificationService. `Sponsor` became an embedded `SponsorName` field on the `Gift` document (denormalized, no join). Added an `Attributes` dictionary to literally demonstrate varying fields per category. Response shape (`GET /api/gifts`, `GET /api/gifts/{id}`) is unchanged except for the additive `attributes` field. Seed data is inserted on startup only if the collection is empty (Mongo's equivalent of a startup migration, since Mongo has no schema migrations).

## 6. Current Endpoint List per Service

| Service | Endpoint | Purpose |
|---|---|---|
| Monolith | `POST /api/auth/register`, `POST /api/auth/login` | Auth |
| Monolith | `GET/POST/PUT/DELETE /api/gift`, `POST /api/gift/search` | Product CRUD |
| Monolith | `POST /api/card`, `GET /api/card/get-total` | Ticket purchase |
| Monolith | `GET/POST/PUT/DELETE /api/sponsor` | Sponsor CRUD |
| Monolith | `POST /api/raffle/draw` | Raffle draw |
| Monolith | `GET/POST/PUT/DELETE /api/basket/*` | Cart (unrelated to Phase 2) |
| ProductCatalogService | `GET /health`, `GET /api/gifts`, `GET /api/gifts/{id}` | Read-only catalog |
| InventoryService | `GET /health`, `GET /api/inventory/{giftId}`, `POST /api/inventory/validate` | Read-only inventory + validation |
| OrderService | `GET /health`, `GET /api/orders`, `GET /api/orders/{id}` | Read-only order visibility |
| NotificationService | `GET /health`, `POST /api/notifications/test`, `GET /api/notifications`, `GET /api/notifications/{id}` | Notification log demo |

## 7. Verification Results

| Check | Result |
|---|---|
| `docker compose up` — all 7 containers | ✅ running (`sqlserver`, `mongodb` healthy) |
| ProductCatalogService `/health`, `/swagger` | ✅ 200 |
| `GET /api/gifts` — MongoDB-backed, varying `Attributes` per category | ✅ 200, confirmed different attribute keys per gift |
| `GET /api/gifts/{id}` existing / missing | ✅ 200 / 404 |
| InventoryService read/validate | ✅ 200, own DB unaffected |
| OrderService read | ✅ 200, own DB unaffected |
| NotificationService | ✅ 200, MongoDB unaffected |
| Monolith Swagger | ✅ 200 |
| Order placement end-to-end (monolith) | ✅ purchase succeeded, own `AvailableTickets` decremented |

## 8. Remaining Gap Before Phase 3

Phase 2 course requirements are now fully satisfied: 4+ services, database-per-service, ProductCatalogService on a document database, OrderService relational, at least one more NoSQL decision already present (NotificationService/MongoDB) with a second NoSQL family (Redis, key-value) explicitly planned for Phase 4 per the course's own hint.

**The one deliberately deferred gap:** write ownership (order creation, inventory decrement, gift management) still lives entirely in the monolith. This is intentional and ADR-backed (ADR-004, incremental migration) — moving it now, without the reserve/commit/release strategy already designed in [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md), would reopen the oversell risk the current single-transaction design prevents. This does not block Phase 3 (Gateway/BFF/Load Balancing), which operates on top of the services as they exist today.
