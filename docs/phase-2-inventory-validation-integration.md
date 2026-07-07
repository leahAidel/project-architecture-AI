# Phase 2: Inventory Validation Integration

Documents the current state after wiring the monolith purchase flow to call InventoryService for a non-mutating availability pre-check. No application code changes are made as part of this document.

## 1. What Changed

- The monolith's purchase flow (`CardBLL.Add`) now calls InventoryService's `POST /api/inventory/validate` before proceeding.
- InventoryService performs non-mutating availability validation only — it reads `AvailableTickets` and returns whether the requested quantity is available; it does not write anything.
- The monolith still performs the final validation and the actual `AvailableTickets` decrement (`GiftDAL.DecrementAvailableTickets`), committed together with card creation in the existing single `SaveChangesAsync()` (see the Phase 1 atomicity fix).

## 2. Why This Is Safe

- The existing monolith transaction remains authoritative — InventoryService's response only adds an earlier rejection point, it does not replace the monolith's own check.
- Failed validation (either from InventoryService or the monolith's own check) does not create `Card` records — both checks happen before any card is staged.
- Failed validation does not decrement `AvailableTickets` — the decrement only happens after both checks pass, as part of the same atomic save.
- If InventoryService is temporarily unavailable, the monolith's `InventoryServiceClient` fails open (logs a warning, proceeds) and the monolith's own `GiftDAL` check remains the deciding safety check — purchases keep working even if InventoryService is down.

## 3. Current Architecture Limitation

- InventoryService does not yet own inventory mutation — it can only read and validate, not decrement.
- Both the monolith and InventoryService still read the same shared `Gifts` table in the same database (per ADR-002, this is intentionally not yet resolved).
- This is a transitional state, not the final architecture — it adds a service boundary and a network call without yet changing who owns the data or the write path.

## 4. Next Architectural Concern

- Moving the inventory decrement itself out of the monolith and into InventoryService will break the current single-transaction safety: today, decrement + card creation commit together in one `SaveChangesAsync()`; once they're two services, that atomicity is no longer available for free.
- Before implementing mutation in InventoryService, a clear consistency strategy is needed — such as a reserve/commit/release flow (outlined in [phase-2-inventoryservice-plan.md](phase-2-inventoryservice-plan.md)) or another explicit approach to avoid overselling once the transaction boundary is split across services.
