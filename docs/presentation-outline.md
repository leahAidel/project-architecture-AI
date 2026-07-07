# Presentation Outline (10 Minutes)

## 1. Before/After Architecture (2 min)

- **Before (Phase 1):** single .NET 8 Web API, single SQL Server database, all domains (Product/Order/Inventory/Auth/Raffle) in one binary. Show the Phase 1 diagram ([`phase-1-monolith-baseline.md`](phase-1-monolith-baseline.md)).
- **After (Phase 5):** Gateway-fronted set of services — monolith (writes) + 4 extracted services + BFF, async saga over RabbitMQ, Redis cache, centralized logging. Show the final diagram ([`final-architecture.md`](final-architecture.md) Section 1).
- One sentence framing: *"Every step was incremental and independently verified — the monolith never stopped working."*

## 2. Phase Walkthrough (3 min)

Quick, one-line-per-phase — this is a tour, not a deep dive (the deep dive is in the docs):
- **Phase 1:** monolith + Docker Compose, inventory field added, atomic purchase transaction.
- **Phase 2:** split into 4 services, database-per-service (SQL Server + MongoDB for ProductCatalog/Notification), ADRs written before each step.
- **Phase 3:** YARP Gateway (single entry point), BFF (Order Details aggregation), 2 ProductCatalogService replicas load-balanced with active health checks.
- **Phase 4:** RabbitMQ + MassTransit choreography saga (OrderPlaced → InventoryReserved/Rejected → OrderConfirmed/Cancelled → Notification), idempotent consumers, Redis cache-aside.
- **Phase 5:** Seq log aggregation, real Docker healthchecks, CorrelationId threaded from the Gateway through every RabbitMQ message.

## 3. Two Defended Decisions (3 min)

Pick two — recommended pair:

**A. Database choice: MongoDB for ProductCatalogService.**
- Why: gift categories have genuinely different extra attributes (Vacation → Destination/Nights, Furniture → Material/Warranty); a document model stores this natively via a flexible `Attributes` field, no EAV table or sparse columns needed.
- Tradeoff acknowledged: BASE/eventual consistency is fine here because catalog browsing isn't safety-critical — unlike the money-and-inventory path, which stayed relational (ACID) on purpose.
- Be ready to explain CAP/ACID/BASE vocabulary if asked (see [ADR-003](adr/ADR-003-Polyglot-Persistence.md)).

**B. Technology substitution: YARP instead of Ocelot, MassTransit 8.x instead of 9.x.**
- YARP: native .NET library, built-in round-robin + active health checks, minimal config — chosen because the course explicitly wants aggregation logic kept out of the gateway, and YARP's narrower "just a reverse proxy" scope matches that better than Ocelot's heavier framework conventions.
- MassTransit 8.x: version 9 introduced a commercial license requirement discovered mid-implementation (a real, in-the-moment engineering decision, not a hypothetical) — pinned to 8.3.4, the last free major version.

*(Alternative second decision if preferred: Redis TTL-based invalidation over write-triggered — defensible because ProductCatalogService genuinely has no write endpoint to hook a cache-clear into.)*

## 4. Demo Plan (Live, ~1.5 min if time allows — else show captured evidence)

1. `docker compose ps` — everything healthy.
2. Place a successful order → show `Confirmed` status + notification.
3. Place a doomed order (huge quantity) → show `Cancelled` status + compensation notification, inventory unchanged.
4. Open Seq, filter by the `X-Correlation-Id` from one of the above → show the full cross-service trace in one query.
5. (If time) show `X-Served-By` alternating across two `curl` calls to prove load balancing.

If live demo isn't feasible in the room, use the captured evidence from [`demo-evidence.md`](demo-evidence.md) instead — same script, pre-recorded.

## 5. Limitations / Future Work (1 min)

- Write ownership is still split: OrderService/InventoryService own their *saga* writes, but Gift/Sponsor management and the monolith's original synchronous purchase path still live in the monolith — full write migration needs the reservation/consistency strategy already designed but not yet implemented.
- Database-per-service is logical, not physical (shared SQL Server/MongoDB containers) — a real deployment would split these onto separate instances.
- No bonus phases attempted (CI/CD, orchestrated saga, search/graph DB, Polly resilience, Grafana) — explicitly out of scope for this submission, called out rather than silently skipped.
- Seq runs with authentication disabled — fine for a local demo, not for production.

## Timing Recap

| Section | Time |
|---|---|
| Before/After | 2 min |
| Phase walkthrough | 3 min |
| Two defended decisions | 3 min |
| Demo | 1.5 min |
| Limitations | 1 min |
| **Total** | **~10 min** |
