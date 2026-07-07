# Phase 2: Final Architecture Summary

This document summarizes the Phase 2 microservice extraction work performed on top of the Phase 1 monolith baseline. No application code is changed as part of this document.

## 1. Objectives Achieved

Phase 2's goal was to begin transforming the Phase 1 Chinese Auction monolith into a production-grade microservices architecture — incrementally, without ever breaking the working system. This was achieved by:

- Extracting four independent services (ProductCatalogService, InventoryService, OrderService, NotificationService) alongside the monolith, each starting as a minimal skeleton and growing one verified step at a time.
- Introducing real service-to-service communication (the monolith calling InventoryService for a purchase pre-check) without touching the monolith's core purchase transaction.
- Giving three of the four new services their own database, proving out database-per-service in practice rather than just on paper.
- Introducing polyglot persistence via NotificationService + MongoDB, alongside the SQL Server used everywhere else.
- Documenting every decision as an ADR or planning doc *before* implementing it, so each step had a stated rationale and a stated set of risks going in.
- Keeping the monolith's purchase flow — Gift creation, ticket purchase, atomic inventory decrement — fully intact and independently verified after every single step.

## 2. Current Architecture

| Service | Database | Current Responsibility |
|---|---|---|
| Monolith (`project`) | SQL Server — `MechiraSinit` | Owns all writes: Gift/Sponsor management, ticket purchase (`Card` creation), atomic `AvailableTickets` decrement, Raffle draws, Auth |
| ProductCatalogService | SQL Server — `ProductCatalogServiceDb` | Read-only Gift catalog (`GET /api/gifts`, `GET /api/gifts/{id}`) |
| InventoryService | SQL Server — `InventoryServiceDb` | Read-only inventory visibility (`GET /api/inventory/{giftId}`) + non-mutating validation (`POST /api/inventory/validate`), called by the monolith as a purchase pre-check |
| OrderService | SQL Server — `OrderServiceDb` | Read-only order/ticket visibility (`GET /api/orders`, `GET /api/orders/{id}`) |
| NotificationService | MongoDB — `NotificationDb` | Notification log persistence only (`POST /api/notifications/test`, `GET /api/notifications[/{id}]`); no real sending, not wired to any event yet |

All five run together via a single `docker compose up`.

## 3. Database Ownership

Each of the three SQL-backed services was migrated from reading the monolith's shared database to owning its own logical database on the same SQL Server container:

- **ProductCatalogServiceDb** — `Gifts`, `Sponsors` (trimmed, display-oriented copies of the monolith's schema, seeded independently).
- **InventoryServiceDb** — `InventoryItems` (`GiftId` + `AvailableTickets` only — no gift metadata at all).
- **OrderServiceDb** — `Orders` (`UserId`, `GiftId`, and a `GiftName` *snapshot* — no join back to catalog data).

The monolith's own `MechiraSinit` database is untouched and remains the sole source of truth for writes. "Owns its own database" here means a separate logical database, not yet a separate physical SQL Server instance — a deliberately minimal first cut of database-per-service (see [phase-2-database-per-service-plan.md](phase-2-database-per-service-plan.md)).

## 4. Polyglot Persistence

- **SQL Server** is used by the monolith and all three business-data services (ProductCatalog, Inventory, Order) — relational, transactional data that benefits from the strong consistency EF Core + SQL Server already provided in Phase 1.
- **MongoDB** is used by NotificationService for notification logs.
- **Why MongoDB for notifications:** notification records are simple, schema-flexible, append-mostly documents (type, recipient, subject, message, status, timestamp) with no relational joins and no need for cross-record transactions — a good fit for a document store, and a deliberate choice to demonstrate that not every service needs to default to the same relational technology the monolith started with.

## 5. Service Communication

- **Monolith → InventoryService:** the only real synchronous service-to-service call in the system today. The monolith's `CardBLL` calls InventoryService's `POST /api/inventory/validate` as a pre-check before its own authoritative check and decrement. The call is fail-open — if InventoryService is unreachable, the monolith logs a warning and relies entirely on its own check.
- **All other services are currently independent** — ProductCatalogService, OrderService, and NotificationService are not called by, or calling, anything else. They are purely additive read models (or, for Notifications, an isolated write target) sitting beside the monolith.

## 6. Transitional Limitations

- The monolith still owns all writes — Gift/Sponsor management, ticket purchases, inventory decrement, raffle draws.
- ProductCatalogService, InventoryService, and OrderService currently expose **read models only** — none of them can create or modify anything.
- Temporary data divergence between databases is expected and already observed in practice: InventoryService can report availability that disagrees with the monolith's real, authoritative count (see [phase-2-database-consistency-notes.md](phase-2-database-consistency-notes.md)), and OrderService's view of "orders" is static seed data that does not reflect real purchases happening in the monolith.
- NotificationService is not yet connected to any business event — no purchase, raffle, or registration event triggers a notification log entry today.

## 7. Architectural Decisions

Four ADRs were written before implementation began and guided every extraction decision:

- **ADR-001 (Split Monolith)** — decided the target service boundaries (ProductCatalog / Inventory / Order / Notification) and the domain mapping (Product=Gift, Order=Card, Inventory=`AvailableTickets`).
- **ADR-002 (Database per Service)** — decided each service should eventually own its data, accepting duplication and API/event contracts over direct cross-database access; explicitly allowed a temporary shared-database period during migration.
- **ADR-003 (Polyglot Persistence)** — allowed different services to use different storage technologies, which is what justified MongoDB for NotificationService instead of forcing everything onto SQL Server.
- **ADR-004 (Incremental Migration Strategy)** — set the extraction order (ProductCatalog → Inventory → Order → Notification) based on risk, read/write ratio, and dependency direction, and mandated that the monolith remain working throughout — which every step in this phase was verified against.

Supporting planning docs ([phase-2-service-boundaries.md](phase-2-service-boundaries.md), [phase-2-inventoryservice-plan.md](phase-2-inventoryservice-plan.md), [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md), [phase-2-database-per-service-plan.md](phase-2-database-per-service-plan.md)) translated these ADRs into concrete, ordered implementation steps before any code was written.

## 8. Next Steps (Future Work)

- **Move write ownership to services** — inventory decrement to InventoryService, order/card creation to OrderService, gift management to ProductCatalogService — only after each has a concrete consistency strategy, not just an endpoint.
- **Event-driven communication** — replace ad hoc synchronous calls (like the current validate call) with domain events (e.g. `TicketPurchased`, `GiftCreated`) that other services can react to asynchronously, including eventually triggering NotificationService.
- **Outbox pattern** — once the monolith (or any service) needs to both write to its own database *and* reliably publish an event, an outbox table prevents the classic "DB commit succeeded but event publish failed" inconsistency.
- **Reservation workflow** — the reserve → commit/release flow already designed in [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md), required before inventory decrement can safely leave the monolith's single transaction.
- **Synchronization between databases** — a concrete mechanism (event-driven or scheduled) to keep ProductCatalogServiceDb, InventoryServiceDb, and OrderServiceDb from silently diverging from the monolith's real data, closing the gaps documented in Section 6.

## 9. Conclusion

Phase 2 demonstrates an incremental migration from a working monolith toward a production-grade microservices architecture — service by service, database by database, always verified in Docker before moving to the next step. At no point was the original system broken or bypassed: the monolith's purchase flow, atomicity guarantees, and data remained fully intact and independently testable throughout. What exists today is a deliberately partial, honestly-documented transitional architecture — real service boundaries and real data ownership for reads, with writes and cross-service consistency intentionally deferred until the next phase has a concrete strategy for them, not just an endpoint.
