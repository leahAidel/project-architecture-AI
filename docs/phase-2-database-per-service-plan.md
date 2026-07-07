# Phase 2: Database-per-Service Plan

Planning document only. No code, schema, or data migration is performed as part of this document.

## 1. Current State

- The monolith uses SQL Server (`MechiraSinit`) and still owns all writes — Gift/Sponsor management, Card/ticket purchase, Raffle draws.
- ProductCatalogService reads `Gifts`/`Sponsors` from the same shared SQL Server database.
- InventoryService reads `AvailableTickets` (on `Gifts`) from the same shared SQL Server database.
- OrderService reads `Cards`/`Gifts` from the same shared SQL Server database.
- NotificationService already owns its own store — MongoDB (`NotificationDb`), separate from SQL Server, per the polyglot persistence step already completed.

## 2. Target State

Each service owns its own database:

- **ProductCatalogServiceDb** — Gift catalog + Sponsor display data.
- **InventoryServiceDb** — ticket availability.
- **OrderServiceDb** — Card/order records.
- **NotificationServiceDb / MongoDB** — notification logs (already done).

## 3. Data Ownership

| Service | Owns |
|---|---|
| ProductCatalogService | Gift catalog data; Sponsor display data if needed for showing gifts |
| InventoryService | `GiftId` + `AvailableTickets` |
| OrderService | Card/order records |
| NotificationService | Notification logs (already owned, MongoDB) |

## 4. What Data May Be Duplicated

Once each service has its own database, some read-only reference data will necessarily be duplicated rather than joined live:

- OrderService may store a `GiftName` snapshot alongside each order, rather than joining live against ProductCatalogService's database (as `OrderDAL` does today via `Include(c => c.Gift)`).
- InventoryService stores `GiftId` (and the ticket count) without owning full Gift details (name, price, sponsor, etc.) — it only needs the identifier to key its own inventory record.
- ProductCatalogService does not own order data and has no need to — Cards/orders stay entirely out of its database.

This duplication is expected and accepted in a database-per-service model — it trades a live join for service independence, per ADR-002.

## 5. Migration Strategy

Recommended order, safest first:

1. NotificationService already has its own database (MongoDB) — done.
2. Give ProductCatalogService its own SQL database first — it's the most read-heavy, least write-coupled service.
3. Give InventoryService its own inventory table/database next — small, focused dataset (`GiftId` + `AvailableTickets`), but more sensitive since it's read by the purchase flow.
4. Give OrderService its own orders database last — it has the most dependencies (needs Gift data for display) and sits closest to the transactional purchase path.
5. Move write ownership only after each service's read-only extraction has been stable and verified — splitting reads first, writes later, keeps the monolith's purchase flow safe throughout.

## 6. Risks

- **Data inconsistency between databases** — once Gift data lives in two places (monolith + ProductCatalogServiceDb), they can drift if not kept in sync.
- **Loss of a single transaction** — cross-database operations can no longer rely on one SQL transaction; this is the same class of problem already identified for inventory decrement in [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md).
- **Need for API/event synchronization** — keeping duplicated data (e.g. `GiftName` snapshots in OrderServiceDb) current requires either synchronous API calls or an eventing mechanism; neither exists yet.
- **Duplicate schema/data during transition** — for a period, the same data (e.g. Gift catalog) will exist in both the monolith's database and a service's new database, requiring careful handling to avoid divergence.
- **Migration and seed ordering in Docker** — each new database needs its own container/migration path in `docker-compose.yml`, and startup ordering (who seeds first, who depends on whom) needs the same care already given to the shared SQL Server dependency chain.

## 7. Recommended Next Implementation Step

The next code step should be **creating a separate ProductCatalogService database first** — catalog data is mostly read-only, has the fewest dependents, and is the safest place to prove out the database-per-service pattern before applying it to Inventory or Order, which sit closer to the transactional purchase flow.
