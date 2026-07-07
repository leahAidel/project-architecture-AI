# Phase 4: Async Messaging, Saga & Distributed Cache

## 1. Technology Decisions

**Messaging: RabbitMQ + MassTransit 8.x.** RabbitMQ was chosen (no comparison document required per the course). MassTransit is used as the .NET client abstraction on top of it — it turns publish/consume into plain `IConsumer<T>` classes and `IPublishEndpoint.Publish<T>()` calls instead of raw AMQP channel/exchange/queue plumbing, which is easier to read and explain for a course project. **Note:** MassTransit v9 now requires a commercial license (a recent change by its maintainers); this project pins **MassTransit 8.3.4**, the last fully free/open-source major version, specifically to avoid that.

**Cache: Redis (`redis:7-alpine`)** via `Microsoft.Extensions.Caching.StackExchangeRedis`, using the standard `IDistributedCache` abstraction — no new architectural pattern introduced, just cache-aside around existing reads.

## 2. Saga Architecture (Choreography-Based)

No central orchestrator. Each service reacts to events and publishes the next event; nobody tells anyone else what to do next. New capability added this phase: **OrderService and InventoryService both gained real write/mutation logic for the first time** (previously both were read-only, per Phase 2/3 ADRs). This is a deliberate, additive expansion — the monolith's original synchronous purchase flow (`POST /api/card` → `InventoryService.validate`) is untouched; this saga is a new, parallel order-placement path built on the microservices.

## 3. Event Flow Diagram

```
Client
  │  POST /api/orders {UserId, GiftId, Quantity}
  ▼
OrderService ──creates Order (Pending)──► publishes OrderPlaced
                                                 │
                                                 ▼
                                          InventoryService
                                     stock check + (maybe) decrement
                                                 │
                        ┌────────────────────────┴────────────────────────┐
                        ▼ enough stock                                    ▼ not enough stock
                publishes InventoryReserved                     publishes InventoryRejected
                        │                                                 │
                        ▼                                                 ▼
                  OrderService                                      OrderService
              confirms order (Confirmed)                     cancels order (Cancelled) — compensation
                        │                                                 │
                publishes OrderConfirmed                        publishes OrderCancelled
                        │                                                 │
                        └────────────────────┬────────────────────────────┘
                                              ▼
                                     NotificationService
                              creates a notification log (no real send)
```

Every message carries a `CorrelationId` (Guid), generated once when the order is placed and threaded through every subsequent event — the whole saga for one order is traceable by grepping logs for that one id (see the verification log excerpt in Section 8).

## 4. Message Definitions (`Contracts/` shared library)

| Message | Published by | Consumed by | Fields |
|---|---|---|---|
| `OrderPlaced` | OrderService | InventoryService | `OrderId, UserId, GiftId, Quantity, CorrelationId` |
| `InventoryReserved` | InventoryService | OrderService | `OrderId, GiftId, Quantity, CorrelationId` |
| `InventoryRejected` | InventoryService | OrderService | `OrderId, GiftId, Quantity, Reason, CorrelationId` |
| `OrderConfirmed` | OrderService | NotificationService | `OrderId, UserId, GiftId, Quantity, CorrelationId` |
| `OrderCancelled` | OrderService | NotificationService | `OrderId, UserId, GiftId, Quantity, Reason, CorrelationId` |

These live in a new shared `Contracts` class library, referenced by OrderService, InventoryService, and NotificationService — MassTransit's default RabbitMQ topology derives exchange names from the CLR type, so all three projects need the exact same type.

## 5. Redis Design (Cache-Aside)

- `ProductCatalogService.DAL.GiftDAL` wraps `Get()` and `Get(id)`: check cache → **HIT** (log + return) or **MISS** (log + query MongoDB + populate cache) → return.
- Cache keys: `gift:{id}` and `gifts:all`.
- Shared across both ProductCatalogService replicas (same Redis instance) — verified: replica 2 served a MISS, and the very next call, routed to replica 1, was a HIT against the same cached value.
- Existing API response shape (`GET /api/gifts`, `GET /api/gifts/{id}`) is completely unchanged — caching is invisible to clients.

## 6. Cache Invalidation Strategy

**Chosen: TTL-based expiration (30 seconds), not write-triggered invalidation.**

Why not write-triggered: ProductCatalogService has **no write endpoint** — by design, across every prior phase, all writes still live in the monolith's separate database, and the monolith never touches ProductCatalogService's MongoDB. There is currently no event or API call that *could* trigger a targeted cache invalidation, so implementing one now would mean inventing write/event scope not requested elsewhere in this phase. TTL expiration is a legitimate, simple, fully-functioning invalidation strategy given that constraint, and it's what's actually verified end-to-end (see Section 8).

If/when ProductCatalogService gains its own write path (or subscribes to a `GiftUpdated`-style event), the natural extension is for that write to call a `cache.RemoveAsync(key)` on the same keys — the cache-aside code is already structured to make that a small addition, not a redesign.

## 7. Idempotency

Every consumer is idempotent against redelivery, using a different (deliberately simple) mechanism per service:

- **InventoryService** — a `InventoryReservation` ledger table, unique on `OrderId`. A duplicate `OrderPlaced` finds the existing ledger row and **replays the stored outcome** (Reserved/Rejected) without re-checking or re-decrementing stock.
- **OrderService** — the `Order.Status` field itself is the guard: `ConfirmOrder`/`CancelOrder` only transition an order that's still `Pending`. A duplicate `InventoryReserved`/`InventoryRejected` for an already-terminal order is logged and ignored, but the consumer still republishes the terminal event (see below) so NotificationService gets another chance to record it if the first attempt was lost.
- **NotificationService** — a unique MongoDB index on `(OrderId, Type)` (partial — only applies when `OrderId` is set, so it doesn't affect the older manual test-notification records). A duplicate insert throws a Mongo duplicate-key error, which is caught and treated as a no-op.

Design choice: OrderService **always** publishes `OrderConfirmed`/`OrderCancelled` after handling `InventoryReserved`/`InventoryRejected`, even on a duplicate (no-op) transition. This means a lost/crashed notification attempt is retried for free on redelivery, while NotificationService's own idempotency guard prevents that retry from ever creating a second log entry. Every hop is independently safe to redeliver.

A debug-only endpoint, `POST /api/orders/{id}/replay-placed`, re-publishes the original `OrderPlaced` message for an existing order (same `CorrelationId`) — it exists purely to let this idempotency be demonstrated and verified on demand; it is not part of the real order flow.

## 8. Files Changed

**New:**
- `Contracts/` — shared message library (`OrderPlaced`, `InventoryReserved`, `InventoryRejected`, `OrderConfirmed`, `OrderCancelled`)
- `InventoryService/Models/InventoryReservation.cs`, `Consumers/OrderPlacedConsumer.cs`, migration `AddInventoryReservationLedger`
- `OrderService/Clients/*ProductCatalogClient.cs`, `Consumers/InventoryReservedConsumer.cs`, `Consumers/InventoryRejectedConsumer.cs`, `Models/DTO/PlaceOrderRequestDTO.cs`, migration `AddOrderStatusQuantityCorrelation`
- `NotificationService/Consumers/OrderConfirmedConsumer.cs`, `Consumers/OrderCancelledConsumer.cs`

**Modified:**
- `OrderService/Models/Order.cs` (+`Status`, `Quantity`, `CorrelationId`), DAL/BLL (write methods), `Controllers/OrderController.cs` (+`POST /api/orders`, +debug replay endpoint)
- `InventoryService/DAL/DbContext`/DAL/BLL (reservation ledger + idempotent reserve/reject)
- `NotificationService/Models/NotificationLog.cs` (+`OrderId`), DAL (`AddIdempotent`, `EnsureIndexesAsync`), BLL (`CreateSagaNotification`)
- `ProductCatalogService/DAL/GiftDAL.cs` (Redis cache-aside + HIT/MISS logging), `Program.cs` (Redis registration)
- `docker-compose.yml` — added `rabbitmq`, `redis` services; env vars for all 3 messaging services + both ProductCatalogService replicas
- `OrderService/Dockerfile`, `InventoryService/Dockerfile`, `NotificationService/Dockerfile` + root `.dockerignore` — build context changed to the repo root so the shared `Contracts` project can be copied into the image

## 9. Issues Hit and Fixed

- Docker builds for the 3 messaging services initially failed: their Dockerfiles used `context: ./ServiceName`, which can't see the sibling `Contracts` project. Fixed by changing `context: .` (repo root) with `dockerfile: ServiceName/Dockerfile`, and adding a root-level `.dockerignore`.
- MassTransit 9.1.2 (the version `dotnet add package` installed by default) throws `ConfigurationException: license must be specified` at startup — a recent commercial licensing change. Downgraded to **8.3.4** (free) across all three services.

## 10. Verification Results (see full log excerpt during the actual run)

| Check | Result |
|---|---|
| Build (9 projects) | ✅ 0 errors |
| `docker compose up` — all 12 containers | ✅ (added: rabbitmq, redis) |
| Successful order flow | ✅ `POST /api/orders` (GiftId 3, qty 2) → `Pending` → `Confirmed`; inventory 8→6 |
| Failed/out-of-stock order flow | ✅ (GiftId 3, qty 100) → `Pending` → `Cancelled`; inventory unchanged at 6 |
| Compensation executed | ✅ no decrement occurred for the rejected order |
| Notification creation | ✅ `OrderConfirmed` and `OrderCancelled` log entries created with correct order details |
| Redis cache MISS | ✅ logged on first read |
| Redis cache HIT | ✅ logged on second read — confirmed **shared** across both ProductCatalogService replicas |
| TTL invalidation | ✅ fresh MISS confirmed after 30s expiration |
| Duplicate message handling | ✅ replayed `OrderPlaced` for a Confirmed order → Inventory ledger replay (no re-decrement), Order stayed Confirmed, Notification duplicate rejected — all three logged explicitly |
| Regression: monolith, BFF, load balancing | ✅ all still working unchanged |
