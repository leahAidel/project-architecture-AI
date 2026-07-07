# Phase 2: InventoryService Plan

Planning document only. No code, schema, or purchase-flow changes are made as part of this document.

## 1. Purpose of InventoryService

- Own ticket availability for each gift.
- Validate requested ticket quantity against what's available.
- Decrease available tickets after a successful purchase.
- Prevent purchases when not enough tickets are available.

## 2. Current Monolith Inventory Behavior

- Inventory is currently represented by `Gift.AvailableTickets`.
- The purchase flow (`CardBLL.Add` → `GiftDAL.DecrementAvailableTickets`) validates `AvailableTickets >= quantity` before creating any cards.
- A failed purchase (insufficient tickets) does not decrease inventory — the exception is thrown before anything is staged.
- A successful purchase decreases `AvailableTickets` by `quantity`.
- The flow is atomic: the decrement and all `Card` inserts are staged in-memory and committed together with one `SaveChangesAsync()` call (see the Phase 1 atomicity fix).

## 3. Future InventoryService Responsibility

InventoryService should eventually expose APIs such as:

- `GET /api/inventory/{giftId}` — current available quantity.
- `POST /api/inventory/reserve` — tentatively hold tickets for a pending order.
- `POST /api/inventory/release` — return reserved tickets if an order fails/expires.
- `POST /api/inventory/commit` — finalize a reservation once the order succeeds.

Reserve/commit/release exists to avoid overselling once Order and Inventory are separate services and can no longer share one `SaveChangesAsync()` transaction — a two-phase reserve-then-commit (or release-on-failure) pattern replaces the atomicity the monolith currently gets for free from EF Core.

## 4. Why Inventory Is More Sensitive Than ProductCatalog

- ProductCatalog is read-only; Inventory modifies business-critical data.
- Inventory must actively prevent overselling — a wrong answer here has real financial/fairness consequences (unlike a stale product description).
- OrderService will depend on InventoryService for every purchase, making it a hard dependency on the critical path, not a side lookup.

## 5. Temporary Transition Strategy

Introduce InventoryService carefully, in the same incremental spirit as ProductCatalogService:

1. Start with a service skeleton and a `/health` endpoint — no DB access.
2. Then add a read-only inventory endpoint (`GET /api/inventory/{giftId}`), reading `AvailableTickets` from the existing `Gifts` table.
3. Only later move the decrement logic itself out of the monolith's purchase flow.
4. During the transition, `AvailableTickets` may still remain a column on the existing `Gifts` table — it does not need its own table/database until decrement logic actually moves.

## 6. Safest Implementation Order

1. Create InventoryService skeleton.
2. Add Docker support.
3. Add read-only `GET /api/inventory/{giftId}`.
4. Add a validation endpoint (e.g. "can I buy N tickets?") without mutating any data.
5. Only after tests pass, move the inventory decrement logic out of the monolith's purchase flow.
6. Later, give InventoryService its own database/table (per ADR-002).

## 7. Risks

- **Race conditions** — concurrent purchases near the last ticket without proper locking/reservation.
- **Overselling** — once decrement moves out of the monolith's single transaction, a naive check-then-decrement across two services reopens the oversell window.
- **Loss of atomic transaction** — Card creation (OrderService) and inventory decrement (InventoryService) can no longer share one `SaveChangesAsync()`; this is the core problem reserve/commit/release is meant to solve, and it isn't solved yet.
- **Startup order** — if InventoryService temporarily reads the shared DB, it depends on the monolith's migrations having run first (same soft-ordering issue seen with ProductCatalogService).
- **Duplicate inventory logic during migration** — until the monolith's decrement logic is actually removed, both the monolith and InventoryService could theoretically read/reason about `AvailableTickets`, risking drift if not carefully sequenced.

## 8. Next Step Recommendation

The next implementation step should be the **InventoryService skeleton only** — a new project with a `/health` endpoint, Swagger, and Docker support, with **no database access and no mutation logic** yet. This mirrors exactly how ProductCatalogService was started.
