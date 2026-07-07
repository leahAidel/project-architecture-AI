# ADR-002: Database per Service

## Status

Accepted

## Context

The current monolith uses one SQL Server database shared by all features.

In a microservices architecture, each service should own its own data and should not directly access another service's database.

## Decision

Each microservice will eventually have its own database.

Planned ownership:

| Service               | Data Ownership                 |
| --------------------- | ------------------------------ |
| ProductCatalogService | Gifts and catalog-related data |
| InventoryService      | Available ticket inventory     |
| OrderService          | Card / ticket purchase data    |
| NotificationService   | Notification records           |

## Rationale

Database-per-service prevents tight coupling between services.

Each service will expose its data through APIs or events instead of allowing other services to access its database directly.

## Consequences

* Services will be more independent.
* Data duplication may be required.
* Cross-service transactions will not use one shared database transaction.
* The system will need clear API contracts between services.
* During migration, the monolith may temporarily still use the existing database until each service is extracted safely.


# ADR-002: מסד נתונים לכל שירות

## סטטוס

נתקבל

## הקשר

המונולית הנוכחי משתמש במסד נתונים אחד של SQL Server המשותף לכל התכונות.

בארכיטקטורת מיקרו-שירותים, כל שירות צריך להיות הבעלים של הנתונים שלו ולא צריך לגשת ישירות למסד הנתונים של שירות אחר.

## החלטה

בסופו של דבר לכל מיקרו-שירות יהיה מסד נתונים משלו.

בעלות מתוכננת:

| שירות | בעלות על נתונים |
| ----------------------- | ------------------------------ |
| ProductCatalogService | נתונים הקשורים למתנות ולקטלוגים |
| InventoryService | מלאי כרטיסים זמין |
| OrderService | נתוני רכישת כרטיסים/כרטיסים |
| NotificationService | רשומות הודעות |

## רציונל

מסד נתונים לכל שירות מונע צימוד הדוק בין שירותים.

כל שירות יחשוף את הנתונים שלו דרך ממשקי API או אירועים במקום לאפשר לשירותים אחרים גישה ישירה למסד הנתונים שלו.

## השלכות

* השירותים יהיו עצמאיים יותר.
* ייתכן שיידרש שכפול נתונים.
* עסקאות בין שירותים לא ישתמשו בטרנזקציית מסד נתונים משותפת אחת.
* המערכת תזדקק לחוזי API ברורים בין שירותים.
* במהלך ההעברה, המונולית עשויה להמשיך להשתמש באופן זמני במסד הנתונים הקיים עד שכל שירות יחולץ בבטחה.