# ADR-004: Incremental Migration Strategy

## Status

Accepted

## Context

The current monolith is working correctly after Phase 1.

It includes Docker, Swagger, EF Core migrations, SQL Server, JWT authentication, and a working ticket purchase flow.

Moving directly from a working monolith to multiple services is risky.

## Decision

The migration to microservices will be done incrementally.

The system will not be rewritten from scratch.

The safest extraction order is:

1. ProductCatalogService
2. InventoryService
3. OrderService
4. NotificationService

## Rationale

ProductCatalogService is the safest service to extract first because it is mostly read-oriented and has fewer dependencies on the purchase flow.

InventoryService will be extracted after the catalog because it affects ticket availability.

OrderService will be extracted after inventory because it depends on both product and inventory data.

NotificationService can be added later because it is less critical to the core purchase transaction.

## Consequences

* The working monolith remains stable during the migration.
* Each step can be tested separately.
* The project avoids unnecessary refactoring.
* Some temporary duplication or shared DTOs may exist during the transition.
* The final goal remains full service separation with database ownership per service.
