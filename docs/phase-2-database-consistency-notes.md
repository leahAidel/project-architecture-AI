# Phase 2: Database Consistency Notes

Documents the current data-consistency state after giving ProductCatalogService, InventoryService, and OrderService their own databases. No application code changes are made as part of this document.

## 1. What Changed

- ProductCatalogService now reads from its own `ProductCatalogServiceDb`.
- InventoryService now reads/validates from its own `InventoryServiceDb`.
- OrderService now reads from its own `OrderServiceDb`.
- The monolith still owns the real purchase transaction and the actual `AvailableTickets` decrement, against its own database, unchanged.

## 2. Observed Behavior

During verification of the InventoryServiceDb migration, this was directly observed:

- InventoryService said a gift's tickets were available (`isAvailable: true`), based entirely on `InventoryServiceDb`'s own (seeded, independent) data.
- The monolith rejected the purchase anyway (`400 Bad Request`), based on its own database, where that same gift actually had `0` tickets remaining.

**This is expected during the transition** — the two databases no longer share a source of truth, and nothing keeps their `AvailableTickets` values in sync yet.

## 3. Why This Is Safe for Now

- InventoryService's validation is only a pre-check — it can reject early, but a "yes, available" answer from it is not the final word.
- The monolith still performs the final, authoritative check against its own database before creating any `Card`.
- The monolith still owns the actual decrement — InventoryService cannot mutate anything.
- Failed purchases still do not create `Card` records or decrement inventory, regardless of what InventoryService's pre-check said (see the Phase 1 atomicity fix, untouched by any of this).

In short: InventoryService being "wrong" (out of sync) can at worst cause an unnecessary rejection or an unnecessary pass-through to the monolith's real check — it can never cause an incorrect purchase to succeed, because the monolith's own check is still the one that actually gates card creation.

## 4. Why This Is Not Final Architecture

- Data may diverge between service databases indefinitely as-is — there is no mechanism keeping `InventoryServiceDb` (or `ProductCatalogServiceDb`) aligned with the monolith's real data.
- Eventually, inventory writes must move to InventoryService for it to be a real owner of that data, not just a parallel read-only view.
- A synchronization or reservation strategy (see [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md)) is required *before* monolith ownership of the decrement is removed — without it, moving the write would reopen the exact oversell/inconsistency risk the current single-transaction design prevents.

## 5. OrderService Divergence

Giving OrderService its own database introduces the same class of divergence already seen with InventoryService, but for order visibility instead of ticket availability:

- OrderService now reads from `OrderServiceDb`.
- The monolith still creates real `Card` records during purchase, against its own database.
- New purchases appear in the monolith database but do not automatically appear in `OrderServiceDb` — there is no synchronization between the two.
- **This is expected during the transition** because writes have not moved to OrderService yet; `OrderServiceDb` currently only contains its original seed data.
- **This is safe for now** because OrderService is read-only demo visibility only — nothing depends on it being current, and no purchase decision is made based on what OrderService reports.
- **This is not final architecture** — a real deployment can't have an "Orders" view that never reflects real orders.

Future options for closing this gap:

1. Move order creation to OrderService (mirrors the eventual inventory-decrement move already discussed for InventoryService).
2. Publish an order-created event from the monolith that OrderService consumes to update its own read model.
3. Synchronize order read models asynchronously (e.g. a periodic or event-driven sync job) without moving write ownership yet.

## 6. Next Step

All three read-side database-per-service migrations (ProductCatalog, Inventory, Order) are now done. The next open work is deciding *how* to close the divergence gaps documented above — for Inventory via the reservation strategy already outlined in [phase-2-inventory-reservation-strategy.md](phase-2-inventory-reservation-strategy.md), and for Order via one of the three options in Section 5 — before any write ownership actually moves out of the monolith.
