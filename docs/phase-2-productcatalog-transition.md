# Phase 2: ProductCatalogService Transition State

This document records the current temporary state after extracting `ProductCatalogService`, per the extraction order defined in [ADR-004](adr/ADR-004-Incremental-Migration.md) and the boundaries in [phase-2-service-boundaries.md](phase-2-service-boundaries.md). No application code is changed as part of this document.

## 1. What Was Extracted

- `ProductCatalogService` was created as a separate .NET 8 Web API project (added to `project.sln`, runs alongside `project`).
- It exposes read-only Gift catalog endpoints: `GET /api/gifts`, `GET /api/gifts/{id}`.
- It runs in Docker beside the monolith (`docker-compose.yml`, service `productcatalog`, port `8081`), with its own `Dockerfile`.

## 2. What Is Still Shared Temporarily

- The existing SQL Server database (`MechiraSinit`), same `sqlserver` container/connection used by the monolith.
- The `Gifts` table.
- The `Sponsors` table.
- Database migrations — still owned and run only by the monolith (`Database.Migrate()` in `project/Program.cs`). `ProductCatalogService` has no migrations of its own and never modifies schema.

## 3. Why This Is Acceptable Temporarily

- This is an incremental migration step (per ADR-004), not the end state.
- `ProductCatalogService` is strictly read-only — no `POST`/`PUT`/`DELETE` endpoints exist.
- No writes are performed from the new service; it only queries existing data with `AsNoTracking()`.
- Existing monolith behavior remains fully unchanged — same endpoints, same purchase flow, same schema.

## 4. Current Limitations

- `ProductCatalogService` does not yet own its own database (violates the target state in [ADR-002](adr/ADR-002-Database-Per-Service.md), by design, for now).
- It depends on the monolith's migrations being applied first; `docker-compose.yml` only guarantees the `api` container has *started* before `productcatalog` starts, not that migrations have *finished* (see the note in the previous Docker step). This has not caused issues in practice since migration is fast, but it is a soft ordering guarantee.
- Gift endpoints still exist in the monolith (`GiftController` in `project`) — nothing has been removed there.
- This is not the final database-per-service state; `Gift`/`Sponsor` data ownership has not moved.

## 5. Next Planned Step

- Start planning `InventoryService` extraction.
- `InventoryService` will own `AvailableTickets` in the future.
- No implementation should be done as part of this document — planning only.
