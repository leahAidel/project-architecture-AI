# Demo Evidence Guide

Exact screenshots/logs to capture for submission. Run `docker compose up` first and let all services reach `(healthy)`.

## 1. `docker compose ps` — All Services Healthy

```bash
docker compose ps
```
**Capture:** terminal screenshot showing every app service (`api`, `productcatalog1`, `productcatalog2`, `inventoryservice`, `orderservice`, `notificationservice`, `bff`, `gateway`) and infra (`sqlserver`, `mongodb`, `rabbitmq`, `redis`) as `Up ... (healthy)`.

## 2. Saga Happy Path

```bash
curl -i -X POST http://localhost:8090/api/orders -H "Content-Type: application/json" \
  -d '{"userId":2,"giftId":1,"quantity":1}'
```
**Capture:**
- The response: `202 Accepted`, body with `"status":"Pending"`, and the `X-Correlation-Id` response header.
- After a couple seconds: `curl -s http://localhost:8090/api/orders/{id}` showing `"status":"Confirmed"`.
- `curl -s http://localhost:8090/api/notifications` showing the new `OrderConfirmed` entry.
- Terminal logs from all three services showing the chain (or better: the Seq trace from Section 5 below, which is cleaner).

## 3. Compensation (Failure) Path

```bash
curl -i -X POST http://localhost:8090/api/orders -H "Content-Type: application/json" \
  -d '{"userId":2,"giftId":1,"quantity":9999}'
```
**Capture:**
- The response: `202 Accepted`, `"status":"Pending"`, `X-Correlation-Id` header.
- `curl -s http://localhost:8090/api/orders/{id}` showing `"status":"Cancelled"`.
- Inventory unchanged: `curl -s http://localhost:8090/api/inventory/1` before and after — same number, proving no decrement occurred.
- `curl -s http://localhost:8090/api/notifications` showing the new `OrderCancelled` entry with the rejection reason in the message.

## 4. Redis Cache MISS / HIT

```bash
# First call — MISS (cold)
curl -s -o /dev/null http://localhost:8090/api/gifts/1

# Second call — HIT (same value, possibly served by the other replica)
curl -s -o /dev/null http://localhost:8090/api/gifts/1

docker compose logs productcatalog1 productcatalog2 --tail 10
```
**Capture:** log lines showing `Cache MISS for gift:1` followed by `Cache HIT for gift:1` — ideally from *different* replica containers, which additionally proves the cache is shared (not per-instance). Optionally also demonstrate TTL: wait 30s, repeat, show a fresh MISS.

## 5. Seq CorrelationId Trace

1. From Section 2 or 3, copy the `X-Correlation-Id` value.
2. Open `http://localhost:5341` in a browser.
3. In the search box, enter: `CorrelationId = 'paste-the-id-here'`.
4. Sort/confirm events are in chronological order.

**Capture:** a screenshot of the Seq UI showing the full filtered event list for one order — should include entries from `Yarp.ReverseProxy...` (Gateway), `ProductCatalogService.DAL.GiftDAL`, `OrderService.BLL.OrderBLL`, `InventoryService.Consumers.OrderPlacedConsumer`, `OrderService.Consumers.InventoryReservedConsumer` (or `InventoryRejectedConsumer`), and `NotificationService.Consumers.OrderConfirmedConsumer` (or `OrderCancelledConsumer`) — one id spanning every service. Capture this for **both** the happy-path and compensation-path correlation ids if possible (two screenshots).

## 6. Load Balancing (bonus, already covered in Phase 3 but worth re-confirming)

```bash
for i in 1 2 3 4; do curl -s -D - -o /dev/null http://localhost:8090/api/gifts | grep -i x-served-by; done
```
**Capture:** alternating `productcatalog1` / `productcatalog2` in the output.

## Notes for Capture

- Terminal screenshots are fine for all `curl`-based evidence — no need for a GUI HTTP client.
- For Seq, an actual screenshot of the browser UI is stronger evidence than a copy-pasted JSON response.
- Keep the raw JSON responses too (paste into the submission as code blocks) in case a screenshot is hard to read.
