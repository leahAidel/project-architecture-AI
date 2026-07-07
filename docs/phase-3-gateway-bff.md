# Phase 3: Gateway, BFF & Load Balancing

## 1. Technology Decision: YARP over Ocelot

**Chosen: YARP (Yet Another Reverse Proxy).**

- It's a Microsoft-maintained .NET library, not a separate framework — a Gateway built with it is just another plain ASP.NET Core project (`Program.cs` + `appsettings.json`), consistent with every other service in this repo (same Serilog setup, same Dockerfile pattern, same "add a package and configure it" shape).
- Built-in load-balancing policies (RoundRobin, LeastRequests, PowerOfTwoChoices, etc.) and built-in active health checks — exactly what Task 3.3 needs — configured declaratively in `appsettings.json`, no extra package beyond `Yarp.ReverseProxy`.
- Ocelot is a fine alternative (and also .NET-based), but it's a more opinionated, heavier "gateway framework" with its own config conventions (`ocelot.json`, its own aggregation feature). Since the course explicitly wants aggregation logic kept in the BFF, not the gateway, YARP's leaner "just a reverse proxy" scope is a better fit here — it does routing and load balancing and nothing more, which is exactly the boundary this phase asks us to draw.

## 2. Updated Architecture Diagram

```
                          ┌─────────────┐
        Client ─────────► │   Gateway   │  (only public port: 8090)
                          │   (YARP)    │
                          └──────┬──────┘
                                 │ routes by path
        ┌───────────┬───────────┼───────────┬─────────────┬───────────┐
        ▼           ▼           ▼            ▼             ▼           ▼
   ┌─────────┐ ┌──────────┐ ┌─────────┐ ┌──────────┐ ┌────────────┐ ┌─────┐
   │Monolith │ │ProductCat │ │Inventory│ │OrderSvc  │ │Notification│ │ BFF │
   │  (api)  │ │ (x2, LB)  │ │Service  │ │          │ │  Service   │ │     │
   └────┬────┘ └────┬──────┘ └────┬────┘ └────┬─────┘ └─────┬──────┘ └──┬──┘
        │           │             │           │             │           │
        │           └──────MongoDB┘           │             MongoDB     │
        │                                     │                         │
     SQL Server ◄─────────────────────────────┘                         │
   (MechiraSinit, ProductCatalogServiceDb via Mongo,                    │
    InventoryServiceDb, OrderServiceDb)                                  │
                                                                          │
   BFF calls OrderService + InventoryService directly (internal network),│
   and calls the Gateway for ProductCatalogService (to reuse its LB) ◄───┘
```

None of the backend services (`api`, `productcatalog1/2`, `inventoryservice`, `orderservice`, `notificationservice`, `bff`) publish a host port anymore — only the **Gateway** (`8090`) is reachable from outside Docker. `sqlserver` (1433) and `mongodb` (27017) stay exposed for grading/debugging convenience (they're data stores, not API services).

## 3. Gateway Responsibilities vs. BFF Responsibilities

| | Gateway | BFF |
|---|---|---|
| Does | Path-based routing, load balancing across ProductCatalogService replicas, active health checks | Aggregates multiple downstream calls into one client-shaped response |
| Does not | Aggregation, business logic, response shaping | Routing decisions, load balancing (delegates to the Gateway for the one service that needs it) |
| Talks to | Every backend service (1:1 proxy) | OrderService + InventoryService directly; ProductCatalogService via the Gateway |
| Public? | Yes — the only public entry point | No — only reachable through the Gateway (`/bff/*`) |

This mirrors the course's own framing: routing/rate-limiting/auth-shaped concerns belong in the Gateway; aggregation and client-specific shaping belong in the BFF.

## 4. Request Flow

**Direct passthrough (e.g. browsing the catalog):**
```
Client → Gateway (/api/gifts) → YARP round-robin → productcatalog1 or productcatalog2 → Mongo
```

**Aggregated (Order Details):**
```
Client → Gateway (/bff/orders/{id}) → BFF
                                        ├─► OrderService (direct)          — order snapshot
                                        ├─► Gateway → ProductCatalogService — live catalog data
                                        └─► InventoryService (direct)      — live availability
                                       BFF combines all three → one JSON response
```

**Purchase (unchanged from Phase 2, now entering via the Gateway):**
```
Client → Gateway (/api/card) → monolith → InventoryService (pre-check, direct) → monolith's own DB transaction
```

## 5. Load Balancing

- Two ProductCatalogService replicas (`productcatalog1`, `productcatalog2`), same image, same MongoDB database, no host ports — reachable only via the Gateway's `productcatalog` cluster.
- YARP `LoadBalancingPolicy: RoundRobin` alternates between them.
- Each replica sets `X-Served-By: <INSTANCE_NAME>` on every response (an env var per replica, read in `Program.cs`), so repeated calls visibly alternate `productcatalog1` / `productcatalog2` in the response headers.
- **Active health checks** (`HealthCheck.Active`, polling `/health` every 5s) let YARP detect and stop routing to a dead replica automatically. Verified: stopping `productcatalog2` caused one transient `502` (the in-flight detection window) and then all subsequent requests correctly served only by `productcatalog1` — the system did not go down. Restarting the replica and waiting for the next health check brought it back into rotation automatically.

## 6. Files Changed

**New projects:**
- `Gateway/` — YARP reverse proxy (`Program.cs`, `appsettings.json` routes/clusters, `Dockerfile`)
- `BffService/` — aggregation service (`Controllers/BffController.cs`, `Clients/*`, `Models/DTO/OrderDetailsDTO.cs`, `Models/External/*`, `Dockerfile`)

**Modified:**
- `ProductCatalogService/Program.cs` — added `X-Served-By` response header middleware
- `docker-compose.yml` — added `gateway`, `bff`, `productcatalog2`; renamed `productcatalog` → `productcatalog1`; removed host `ports:` from all backend services (`expose:` internal-only instead); only `gateway`, `sqlserver`, `mongodb` keep host ports

**Untouched:** every controller, BLL, DAL, model, and DTO in the monolith, ProductCatalogService, InventoryService, OrderService, and NotificationService — all existing response contracts are unchanged.

## 7. Verification Results

| Check | Result |
|---|---|
| Build (whole solution, 7 projects) | ✅ 0 errors |
| All containers start via `docker compose up` | ✅ |
| Only Gateway/sqlserver/mongodb have host ports | ✅ confirmed via `docker compose ps` |
| Gateway routes to monolith, ProductCatalog, Inventory, Order, Notification | ✅ all 200 |
| BFF aggregated `/bff/orders/{id}` | ✅ combines all 3 services correctly; 404 for missing order |
| Load balancing — repeated `/api/gifts` calls | ✅ `X-Served-By` alternates `productcatalog1`/`productcatalog2` |
| Stopping one replica | ✅ one transient 502 during health-check detection window, then fully recovered — system did not break |
| Restarting the replica | ✅ automatically rejoined rotation |
| Full purchase flow via Gateway | ✅ `POST /api/card` → monolith decrement confirmed (1→0 tickets) |

## 8. Remaining Work Before Phase 4

Phase 3 requirements are fully met. Phase 4 (Messaging, Saga, Caching) will replace the still-synchronous purchase flow (`monolith → InventoryService` validate call) with async messaging, introduce the Order Saga, and add Redis caching to ProductCatalogService reads — the second NoSQL family flagged as deferred in [ADR-003](adr/ADR-003-Polyglot-Persistence.md).
