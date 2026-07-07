# Phase 2: Inventory Reservation Strategy

Planning document only. No code, schema, or reserve/commit/release implementation is added as part of this document.

## 1. Problem

Today, the monolith creates the `Card` records and decrements `AvailableTickets` inside a single database transaction — one `SaveChangesAsync()` commits both together (see the Phase 1 atomicity fix), so a purchase either fully succeeds or leaves nothing behind.

If inventory decrement moves out of the monolith and into InventoryService, that single transaction no longer exists: `Card` creation and `AvailableTickets` decrement would happen in two different services against two different (eventually) databases. A plain "check, then decrement, then create cards" across two services reopens the oversell/inconsistency window the current atomic transaction closes today.

## 2. Goal

InventoryService should eventually own inventory mutation while:

- Preventing overselling — never allowing more tickets to be committed than are available.
- Avoiding lost inventory — never permanently losing tickets to a purchase that never actually completed.

## 3. Proposed Reservation Flow

1. OrderService/monolith requests a reservation for a gift and quantity.
2. InventoryService checks availability.
3. InventoryService temporarily reserves the requested quantity (removing it from what's sellable, without treating it as a final sale).
4. If order creation succeeds, the caller sends a **commit** for that reservation — the reservation becomes permanent.
5. If order creation fails (or times out, or is abandoned), the caller sends a **release** — the reserved quantity returns to available stock.

This two-phase approach re-creates, across service boundaries, the same guarantee the single transaction gives today: tickets are never decremented for an order that didn't actually go through.

## 4. Future Endpoints

- `POST /api/inventory/reserve`
- `POST /api/inventory/commit`
- `POST /api/inventory/release`

None of these exist yet — this document defines intent only.

## 5. Transitional Implementation Plan

1. Add reservation DTOs and documentation only (this step).
2. Add an `InventoryReservation` table later, once the shape of a reservation (gift, quantity, status, expiry) is settled.
3. Implement the `reserve` endpoint.
4. Keep the monolith's own decrement in place until reservation is tested independently.
5. Switch the purchase flow to reserve → create order → commit.
6. Remove the old monolith decrement only after verification that reserve/commit/release behaves correctly under normal and failure conditions.

## 6. Risks

- **Reserved tickets not released** — an order that fails without explicitly calling release leaves tickets stuck in a reserved (unsellable, uncommitted) state.
- **Duplicate commit/release calls** — retries or duplicate requests could commit or release the same reservation twice.
- **Race conditions** — concurrent reservations near the last available ticket without proper locking.
- **Network failure between services** — a reserve call that succeeds but whose response is lost to the caller could result in an orphaned reservation or a duplicate reserve attempt.
- **Need for idempotency** — reserve/commit/release must tolerate retries safely (e.g. via an idempotency key or reservation ID) given they cross a network boundary.

## 7. Important Decision

**No inventory mutation should move out of the monolith until reservation storage and failure handling are designed.** The current monolith decrement stays in place as the authoritative safety check until reserve/commit/release has a concrete storage model, expiry/cleanup strategy for abandoned reservations, and an idempotency approach — not just working endpoints.
