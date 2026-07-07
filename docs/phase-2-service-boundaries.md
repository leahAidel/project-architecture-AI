# Phase 2: Service Boundaries

This document maps the existing monolith code (`server/project`) to the future microservice boundaries defined in [ADR-001](adr/ADR-001-Split-Monolith.md), [ADR-002](adr/ADR-002-Database-Per-Service.md), and [ADR-004](adr/ADR-004-Incremental-Migration.md). No code is moved or changed as part of this document — it is a mapping only.

## 1. Current Monolith Overview

| Layer | Files |
|---|---|
| **Controllers** | `AuthController`, `GiftController`, `SponsorController`, `CardController`, `BasketController`, `RaffleController` |
| **BLL** | `UserBLL`, `TokenBLL`, `GiftBLL`, `SponsorBLL`, `CardBLL`, `BasketItemBLL`, `RaffleBLL` (+ `Interface/` for each) |
| **DAL** | `UserDAL`, `GiftDAL`, `SponsorDAL`, `CardDAL`, `BasketItemDAL`, `RaffleDAL`, `ProjectDbContext` (+ `Interface/` for each) |
| **Models** | `Gift`, `Card`, `BasketItem`, `Raffle`, `Sponsor`, `User` |
| **DTOs** | `GiftDTO`, `GiftFilterDTO`, `CardDTO`, `CardHistoryDTO`, `SponsorDTO`, `SponsorFilterDTO`, `RaffleDTO`, `UserDTO`, `UserLogin`, `AuthResponseDTO` |

All layers currently share a single `ProjectDbContext` and a single SQL Server database.

## 2. Future Microservice Boundaries

### ProductCatalogService
- `Controllers/GiftController.cs`
- `BLL/GiftBLL.cs`, `BLL/Interface/IGiftBLL.cs`
- `DAL/GiftDAL.cs`, `DAL/Interface/IGiftDAl.cs`
- `Models/DTO/GiftDTO.cs`, `Models/DTO/GiftFilterDTO.cs`
- `Models/Gift.cs` (excluding `AvailableTickets` — owned by InventorySe

rvice, see below)
- Sponsor code, only for catalog display purposes: `Controllers/SponsorController.cs`, `BLL/SponsorBLL.cs`, `DAL/SponsorDAL.cs`, `Models/Sponsor.cs`, `Models/DTO/SponsorDTO.cs`, `Models/DTO/SponsorFilterDTO.cs` — Sponsor has no other consumer in the system today, so it travels with the catalog.

### InventoryService
- `Gift.AvailableTickets` field (currently part of the `Gift` model — physically inseparable from Product until extracted)
- Validation logic: the `AvailableTickets < quantity` check in `GiftDAL.DecrementAvailableTickets`
- Decrement logic: the mutation of `gift.AvailableTickets` in `GiftDAL.DecrementAvailableTickets`
- **Temporary dependency:** `CardBLL` calls `IGiftDAl.DecrementAvailableTickets` directly and shares one `SaveChangesAsync()` with card creation for atomicity (see the Phase 1 atomicity fix). This in-process call is a stand-in for a future Inventory API/event and must remain until InventoryService is extracted.

### OrderService
- `Controllers/CardController.cs`
- `BLL/CardBLL.cs`, `BLL/Interface/ICardBLL.cs`
- `DAL/CardDAL.cs`, `DAL/Interface/ICardDAL.cs`
- `Models/Card.cs`
- `Models/DTO/CardDTO.cs`, `Models/DTO/CardHistoryDTO.cs`
- Basket code, since it participates in the pre-purchase flow: `Controllers/BasketController.cs`, `BLL/BasketItemBLL.cs`, `DAL/BasketItemDAL.cs`, `Models/BasketItem.cs` — note today the Basket and Card flows are **not wired together** (no checkout endpoint converts a Basket into Cards); this should be resolved before or during extraction, not left implicit.

### NotificationService
- No existing code owns this today.
- Future scope: reacting to purchase events (`CardBLL.Add`) and raffle events (`RaffleBLL.DrawWinners`) to send notifications. Nothing to extract yet — this service is additive.

## 3. Code That Should Remain Shared Temporarily

- Authentication/JWT setup (`Program.cs` JWT config, `AuthController`, `TokenBLL`, `UserBLL`/`UserDAL`/`User` model) — every future service needs identity; splitting this out is its own future step, not part of this extraction sequence.
- Swagger setup (`Program.cs`)
- Serilog setup (`Program.cs`, `appsettings.json`)
- Common response models — none exist explicitly today; if introduced during extraction, keep shared until a service needs to diverge.
- `docker-compose.yml` — one shared compose file during the transition, evolving toward per-service compose/orchestration once services are physically separated.

## 4. Code That Should Not Be Shared Long-Term

- `ProjectDbContext` — must split per service database (per ADR-002).
- EF Core models (`Gift`, `Card`, `BasketItem`, `Raffle`, `Sponsor`, `User`) — each becomes owned by exactly one service.
- DAL classes — each service owns its own data access against its own database.
- BLL/business logic classes — owned per service, no cross-service business logic calls in-process.
- Service-specific DTOs — each service defines its own contract; no shared DTO assembly across service boundaries.

## 5. Recommended Extraction Order

1. **ProductCatalogService** — mostly read-oriented, fewest dependencies on the purchase flow, safest first cut (per ADR-004).
2. **InventoryService** — extracted right after the catalog because `AvailableTickets` lives on `Gift` today; pulling it out forces defining the Product↔Inventory contract before Order needs to call it.
3. **OrderService** — depends on both Product and Inventory being stable services first, since ticket purchase must call out to both instead of joining across a shared `DbContext`; it's also the most transaction-sensitive piece (see the Phase 1 atomicity fix), so it should move only once its dependencies are solid.
4. **NotificationService** — no existing code, not on the critical purchase path, safest to add last as a pure addition once Order/Raffle events exist to react to.

## 6. Next Implementation Step

The next step after this document is to **extract ProductCatalogService first**, using the smallest possible change: move Gift + Sponsor code into its own project/service while keeping the existing database and contracts intact, and only then revisit database-per-service ownership.
