# ADR-001: Split Monolith into Microservices

## Status

Accepted

## Context

The current system is a .NET 8 Web API monolith for a Chinese Auction application.

The project currently contains several business capabilities inside one application:

* Gift management
* Ticket purchase
* Inventory handling
* User/authentication logic
* Raffle-related logic

Phase 2 of the course requires splitting the monolith into microservices.

## Decision

The monolith will be split gradually into the following services:

* ProductCatalogService
* InventoryService
* OrderService
* NotificationService

The existing domain mapping will remain:

| Assignment Concept | Existing Domain       |
| ------------------ | --------------------- |
| Product            | Gift                  |
| Order              | Card                  |
| Inventory          | Gift.AvailableTickets |

## Rationale

This split follows business capabilities:

* ProductCatalogService owns gift catalog data.
* InventoryService owns ticket availability.
* OrderService owns ticket purchases.
* NotificationService owns purchase and system notifications.

This keeps each service focused on one responsibility.

## Consequences

* The system will become more modular.
* Each service can evolve independently.
* Communication between services will be required.
* The migration must be incremental to avoid breaking the working monolith.


ADR-001: פיצול מונולית למיקרו-שירותים
סטטוס
נתקבל

הקשר
המערכת הנוכחית היא מונולית .NET 8 Web API עבור אפליקציית מכירה פומבית סינית.

הפרויקט מכיל כעת מספר יכולות עסקיות בתוך אפליקציה אחת:

ניהול מתנות
רכישת כרטיסים
טיפול במלאי
לוגיקת משתמש/אימות
לוגיקה הקשורה להגרלה
שלב 2 של הקורס דורש פיצול המונולית למיקרו-שירותים.

החלטה
המונולית יפוצל בהדרגה לשירותים הבאים:

ProductCatalogService
InventoryService
OrderService
NotificationService
מיפוי הדומיין הקיים יישאר:

מושג מטלה דומיין קיים
מוצר מתנה
כרטיס הזמנה
מלאי Gift.AvailableTickets
רציונל
פיצול זה עוקב אחר יכולות עסקיות:

ProductCatalogService מחזיקה בנתוני קטלוג המתנות.
InventoryService מחזיקה בזמינות הכרטיסים.
OrderService מחזיקה ברכישות כרטיסים.
NotificationService מחזיקה בהודעות רכישה ומערכת.
זה שומר על כל שירות ממוקד באחריות אחת.

השלכות
המערכת תהפוך מודולרית יותר. כל שירות יכול להתפתח באופן עצמאי.
יידרש תקשורת בין שירותים.
ההגירה חייבת להיות הדרגתית כדי למנוע שבירת המונולית הפעיל.
