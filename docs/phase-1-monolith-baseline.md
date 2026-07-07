# Phase 1 — Monolith Baseline

## 1. Monolith Diagram

```mermaid
graph LR
    Client[Client / Swagger] --> API[.NET 8 Web API Monolith]

    subgraph API
        Controllers --> BLL
        BLL --> DAL
        DAL --> DbContext[EF Core ProjectDbContext]
    end

    DbContext --> Models[(Gift, Card, User, Sponsor, Raffle, BasketItem)]
    DbContext --> DB[(SQL Server)]
```

Text form:
```
Client → Controllers → BLL → DAL → EF Core DbContext → SQL Server
                                          ↑
                                       Models
```

## 2. Endpoint List

### Product (Gift)
| Endpoint | Purpose |
|---|---|
| `GET /api/gift` | List all products |
| `GET /api/gift/{id}` | Get one product |
| `POST /api/gift` (Admin) | Create product, incl. `AvailableTickets` |
| `PUT /api/gift/{id}` (Admin) | Update product |
| `DELETE /api/gift/{id}` (Admin) | Delete product (blocked if tickets sold) |

### Order (Card / ticket purchase)
| Endpoint | Purpose |
|---|---|
| `POST /api/card` | Buy `quantity` tickets for a gift — validates & decrements `AvailableTickets` atomically |
| `GET /api/card/get-total` (Admin) | Total income across all purchases |

### Inventory
No separate endpoint — inventory is exposed as the `AvailableTickets` field on the Gift resource (`GET /api/gift/{id}`) and enforced inside `POST /api/card`:
- Enough tickets → purchase succeeds, `AvailableTickets` decreases.
- Not enough tickets → `400 Bad Request`, nothing is created or decremented.

### Auth (needed for the demo)
| Endpoint | Purpose |
|---|---|
| `POST /api/auth/register` | Create a user |
| `POST /api/auth/login` | Get JWT (used for Swagger "Authorize") |

### Admin (supporting, needed to set up the demo)
| Endpoint | Purpose |
|---|---|
| `POST /api/sponsor` (Admin) | Create sponsor (required FK for a gift) |

## 3. Phase 1 Demo Flow

1. `docker compose up` — starts `sqlserver` + `api`; migrations (incl. `AvailableTickets`) apply automatically.
2. Open Swagger: `http://localhost:8080/swagger`.
3. `POST /api/auth/register` → `POST /api/auth/login` → copy JWT → click **Authorize** → `Bearer <token>`.
4. `POST /api/sponsor` — create a sponsor.
5. `POST /api/gift` — create a gift with `AvailableTickets: 5`.
6. `POST /api/card` — buy `Quantity: 3` tickets.
7. `GET /api/gift/{id}` — confirm `AvailableTickets` dropped from 5 → 2.
8. `POST /api/card` with `Quantity: 10` (more than remaining) → `400 Bad Request`; `GET /api/gift/{id}` confirms `AvailableTickets` is still 2 (unchanged, no partial write).

## 4. Three Monolith Scale Problems

1. **All-or-nothing deployment** — Product, Order, and Inventory logic ship in one binary; a small change to ticket purchasing requires redeploying the entire API, including unrelated Sponsor/Raffle/Auth code.
2. **Single database bottleneck** — Gifts, Cards, Users, Sponsors, and Raffles all share one SQL Server instance; high purchase traffic competes with reporting/admin queries for the same connection pool and locks.
3. **Tight coupling between domains** — `CardBLL` directly depends on `IGiftDAl` to decrement inventory in the same transaction; Product, Order, and Inventory can't scale, fail, or be owned independently — a spike in ticket purchases can't be scaled without scaling the whole monolith.

## 5. Before/After Note

This Phase 1 monolith is **intentionally simple** — one API, one database, minimal added inventory logic — so it can serve as a stable, working baseline. It is not the end state: subsequent phases split Product, Order, and Inventory into independently deployable services with their own data stores, replacing the in-process `CardBLL → GiftDAl` call with inter-service contracts (API calls and, eventually, events) — see [Phase 2](phase-2-final-summary.md) onward.

**Note:** this document is historical — the endpoints above (`localhost:8080` direct access) reflect the Phase 1 state only. From Phase 3 onward, the monolith is no longer exposed directly; all traffic goes through the Gateway (`localhost:8090`). See the root [README.md](../README.md) for the current entry points.
