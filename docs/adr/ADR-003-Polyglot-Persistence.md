# ADR-003: Polyglot Persistence

## Status

Accepted (updated — ProductCatalogService migrated from SQL Server to MongoDB)

## Context

Phase 2 requires polyglot persistence: each service should use the database technology that best fits its data shape and consistency needs, not default to whatever the monolith started with.

The Databases lesson gives us the vocabulary to justify each choice:
- **ACID** (Atomicity, Consistency, Isolation, Durability) — strong transactional guarantees, typical of relational databases.
- **BASE** (Basically Available, Soft state, Eventually consistent) — looser guarantees traded for availability/flexibility, typical of many NoSQL stores.
- **CAP** (Consistency, Availability, Partition tolerance — pick two under a partition) — a single-node SQL Server or MongoDB instance in this project isn't really being tested under network partition, but the *design intent* (CP-leaning vs. AP-leaning) still matters when reasoning about how each service should behave if it were distributed.
- **Consistency model** — strong/immediate vs. eventual, and at what scope (single document/row vs. cross-aggregate).

## Decision (final, per database choice)

| Service | Database | Data Shape | Consistency Model |
|---|---|---|---|
| Monolith | SQL Server (`MechiraSinit`) | Gifts, Cards, Users, Sponsors, Raffles — relational, foreign-keyed | ACID — strong, immediate consistency required for the purchase transaction |
| OrderService | SQL Server (`OrderServiceDb`) | Orders (`UserId`, `GiftId`, `GiftName` snapshot) | ACID — orders represent money/commitments; relational was kept deliberately |
| InventoryService | SQL Server (`InventoryServiceDb`) | `InventoryItem` (`GiftId`, `AvailableTickets`) | ACID for its own writes (none yet — read-only); simple enough that relational adds no cost |
| **ProductCatalogService** | **MongoDB (`ProductCatalogServiceDb`)** | `Gift` documents — name, price, category, embedded `SponsorName`, and a **variable `Attributes` dictionary** that differs per category (e.g. Vacation gifts have `Destination`/`Nights`, Furniture gifts have `Material`/`Warranty`) | BASE — eventual/soft consistency is acceptable for catalog *browsing*; no cross-document transaction is ever needed to display a gift |
| NotificationService | MongoDB (`NotificationDb`) | `NotificationLog` documents — type, recipient, subject, message, status, timestamp | BASE — a notification log is append-mostly, no relational integrity needed between log entries |

## Rationale

**Why ProductCatalogService → document database (MongoDB):**
A gift catalog naturally has *varying attributes per category* — a Vacation gift cares about destination and nights, a Furniture gift cares about material and warranty, a Car gift might care about mileage. Modeling this relationally would mean either a wide sparse table (mostly-null columns) or an EAV (entity-attribute-value) side table — both awkward. A document model embraces this directly: each `Gift` document carries whatever `Attributes` its category needs, with no schema migration required to add a new category with different fields. Catalog reads also don't need ACID transactions — browsing a gift is a single-document read, and staleness of a few seconds (BASE) is completely acceptable for a "what's available to bid on" page. This is a CP-vs-AP-style tradeoff in miniature: we're explicitly choosing to favor availability/flexibility (AP-leaning) over strict immediate consistency for catalog reads, because nothing safety-critical depends on the catalog being instantaneously up to date.

**Why OrderService and the monolith stay relational (SQL Server):**
Money and inventory commitments demand ACID. The monolith's purchase flow creates `Card` records and decrements `AvailableTickets` in one transaction — this is exactly the kind of atomic, all-or-nothing operation ACID guarantees exist for, and exactly the kind of operation that becomes dangerous under BASE's eventual consistency (a "committed" order that later turns out to be inconsistent is not acceptable). OrderService, even though it's currently read-only, was kept relational specifically so that when order *creation* eventually moves to it, it inherits the same ACID guarantees rather than requiring a redesign.

**Why NotificationService → document database (MongoDB):**
Notification logs are simple, schema-flexible, and append-mostly, with no need for joins or cross-record transactions — a good fit for a document store, same reasoning family as ProductCatalogService but for a different reason (structural simplicity/flexibility rather than "varying attributes").

**Why InventoryService stayed relational despite being a candidate for a key-value store:**
`InventoryItem` (`GiftId` → `AvailableTickets`) is small and simple enough that a key-value store (e.g. Redis) would fit conceptually — and this is explicitly planned for Phase 4 (Redis cache-aside on ProductCatalogService reads), which will be this project's key-value NoSQL family. Keeping InventoryService relational for now avoids introducing a third storage technology before it's needed, and it's currently read-only, so there's no write-throughput pressure pushing toward key-value yet.

## Consequences

- The system now genuinely demonstrates polyglot persistence: **relational** (SQL Server — monolith, OrderService, InventoryService) and **document** (MongoDB — ProductCatalogService, NotificationService) are both in active use, for justified, different reasons.
- Development/deployment complexity increased slightly: `docker-compose.yml` now runs two database technologies (SQL Server + MongoDB) instead of one.
- Data consistency between services must be handled carefully — this is already tracked in [phase-2-database-consistency-notes.md](../phase-2-database-consistency-notes.md), which documents observed divergence between the monolith's real data and each service's independent read model.
- A second, distinct NoSQL family (key-value) is planned for Phase 4 via Redis, per [phase-2-final-summary.md](../phase-2-final-summary.md) Section 8 — intentionally deferred rather than added prematurely here.



# ADR-003: התמדה בפורמט רב-תכליתי

## סטטוס

התקבל (עודכן - ProductCatalogService הועבר מ-SQL Server ל-MongoDB)

## הקשר

שלב 2 דורש התמדה בפורמט רב-תכליתי: כל שירות צריך להשתמש בטכנולוגיית מסד הנתונים המתאימה ביותר לצרכי צורת הנתונים והעקביות שלו, ולא להשתמש כברירת מחדל בכל מה שהמונולית התחיל איתו.

שיעור מסדי הנתונים נותן לנו את אוצר המילים כדי להצדיק כל בחירה:

- **ACID** (אטומיות, עקביות, בידוד, עמידות) - ערבויות טרנזקציונליות חזקות, אופייניות למסדי נתונים רלציוניים.

- **BASE** (זמין בסיסי, מצב רך, בסופו של דבר עקבי) - ערבויות רופפות יותר המוחלפות בזמינות/גמישות, אופייניות למאגרים רבים של NoSQL.
- **CAP** (עקביות, זמינות, סובלנות מחיצה - בחרו שניים תחת מחיצה) - מופע של SQL Server או MongoDB בעל צומת יחיד בפרויקט זה לא באמת נבדק תחת מחיצת רשת, אבל *כוונת העיצוב* (הנטה ל-CP לעומת הנטה ל-AP) עדיין חשובה כשחושבים על איך כל שירות צריך להתנהג אם הוא היה מופץ.

- **מודל עקביות** - חזק/מיידי לעומת סופי, ובאיזה היקף (מסמך/שורה בודד לעומת צבירה צולבת).

## החלטה (סופית, לפי בחירת מסד נתונים)

| שירות | מסד נתונים | צורת נתונים | מודל עקביות |
|---|---|---|---|
| Monolith | SQL Server (`MechiraSinit`) | מתנות, כרטיסים, משתמשים, נותני חסות, הגרלות - יחסי, עם מפתח זר | ACID - עקביות חזקה ומיידית הנדרשת לעסקת הרכישה |
| OrderService | SQL Server (`OrderServiceDb`) | הזמנות (`UserId`, `GiftId`, `GiftName` snapshot) | ACID — הזמנות מייצגות כסף/התחייבויות; ה-relational נשמר במכוון |
| InventoryService | SQL Server (`InventoryServiceDb`) | `InventoryItem` (`GiftId`, `AvailableTickets`) | ACID לכתיבות משלו (עדיין אין - לקריאה בלבד); פשוט מספיק כך שה-relational אינו מוסיף עלות |
| **ProductCatalogService** | **MongoDB (`ProductCatalogServiceDb`)** | מסמכי `Gift` — שם, מחיר, קטגוריה, `SponsorName` מוטמע, ומילון **משתנה `Attributes`** המשתנה לפי קטגוריה (למשל, מתנות לחופשה כוללות `Destination`/`Nights`, מתנות לרהיטים כוללות `Material`/`Warranty`) | BASE — עקביות סופית/רכה מקובלת עבור *עיון* בקטלוג; אין צורך בעסקה בין מסמכים כדי להציג מתנה |
| NotificationService | MongoDB (`NotificationDb`) | מסמכי `NotificationLog` - סוג, נמען, נושא, הודעה, סטטוס, חותמת זמן | BASE - יומן התראות מצורף בעיקר, אין צורך בשלמות יחסית בין רשומות יומן |

## רציונל

**למה ProductCatalogService → מסד נתונים של מסמכים (MongoDB):**
לקטלוג מתנות יש באופן טבעי *תכונות משתנות לכל קטגוריה* - מתנת חופשה דואגת ליעד ולילות, מתנת ריהוט דואגת לחומר ואחריות, מתנת רכב עשויה להתחשב בקילומטראז'. מידול יחסי זה יביא לטבלת דלילה רחבה (עמודות ברובן ריק) או טבלת צד EAV (ערך-תכונה-ישות) - שתיהן מסורבלות. מודל מסמכים מאמץ זאת ישירות: כל מסמך `מתנה` נושא את כל ה-`תכונות` שהקטגוריה שלו צריכה, ללא צורך בהעברת סכימה כדי להוסיף קטגוריה חדשה עם שדות שונים. קריאות קטלוג גם אינן דורשות עסקאות ACID - גלישה במתנה היא קריאה של מסמך בודד, ועמידות של כמה שניות (BASE) מקובלת לחלוטין עבור דף "מה זמין להציע עליו". זהו פשרה מיניאטורית בסגנון CP-מול-AP: אנו בוחרים במפורש להעדיף זמינות/גמישות (נטויה ל-AP) על פני עקביות מיידית קפדנית עבור קריאות קטלוג, מכיוון ששום דבר קריטי בטיחותי אינו תלוי בעדכון מיידי של הקטלוג.

**מדוע OrderService והמונולית נשארים יחסיים (SQL Server):**
התחייבויות כסף ומלאי דורשות ACID. זרימת הרכישה של המונולית יוצרת רשומות 'כרטיס' ומקטינה 'כרטיסים זמינים' בעסקה אחת - זהו בדיוק סוג הפעולה האטומית, הכל-או-כלום, ש-ACID מבטיח, ובדיוק סוג הפעולה שהופכת למסוכנת תחת העקביות הסופית של BASE (הזמנה "מחויבת" שמתבררת מאוחר יותר כלא עקבית אינה מקובלת). OrderService, למרות שהוא כרגע לקריאה בלבד, נשמר יחסי במיוחד כך שכאשר *יצירת* הזמנה עוברת אליו בסופו של דבר, היא יורשת את אותן ערובות ACID במקום לדרוש עיצוב מחדש.

**מדוע NotificationService → מסד נתונים של מסמכים (MongoDB):**
יומני התראות הם פשוטים, גמישים מבחינת סכימה, ומבוססים בעיקר על תוספות, ללא צורך בצירופים או עסקאות צולבות - התאמה טובה למאגר מסמכים, אותה משפחת נימוקים כמו ProductCatalogService אך מסיבה שונה (פשטות/גמישות מבנית ולא "מאפיינים משתנים").

**מדוע InventoryService נשאר יחסי למרות היותו מועמד למאגר מפתח-ערך:**
`InventoryItem` (`GiftId` → `AvailableTickets`) הוא קטן ופשוט מספיק כדי שמאגר מפתח-ערך (למשל Redis) יתאים מבחינה רעיונית - וזה מתוכנן במפורש לשלב 4 (הצבת מטמון של Redis בקריאות ProductCatalogService), שתהיה משפחת NoSQL של ​​מפתח-ערך של הפרויקט הזה.