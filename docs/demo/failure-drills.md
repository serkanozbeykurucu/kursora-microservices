# Failure drills & observability demos

Exact commands for Phase 10 demos. Run from the repository root unless noted.
Assume the stack is already up: `docker compose -f deploy/docker-compose.yml up --build -d`.

UIs: Gateway `http://localhost:5000` · Aspire `http://localhost:18888` · Consul `http://localhost:8500` ·
RabbitMQ `http://localhost:15672` (guest/guest) · Mailpit `http://localhost:8025`.

---

## 0. Prerequisites for checkout drills

1. Login as a student and keep the access token:

```bash
curl -s -X POST http://localhost:5000/identity/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"student1@kursora.dev\",\"password\":\"Passw0rd!\"}"
```

2. Pick a published course id from `GET http://localhost:5000/catalog/api/v1/courses`.
3. Add it to the cart (`POST /ordering/api/v1/cart/items`) with `Authorization: Bearer <token>`.
4. Checkout needs a unique `Idempotency-Key` every attempt:

```bash
curl -s -X POST http://localhost:5000/ordering/api/v1/checkout \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: drill-$(date +%s)" \
  -d "{\"cardNumber\":\"4111111111111111\"}"
```

Use card `4111111111110000` when you want a payment failure (metric `kursora.orders.payment_failed`).

---

## 1. Distributed trace (Aspire Dashboard)

1. Open `http://localhost:18888` → Traces.
2. Run one successful checkout (section 0).
3. Filter by service `gateway-service` or `ordering-service` and open the checkout span.

**Expected:** one trace that includes:

| Span area | Why it appears |
|---|---|
| Gateway ASP.NET Core | inbound `/ordering/.../checkout` |
| Ordering ASP.NET Core | checkout request |
| Ordering → Catalog HttpClient | course lookup (`internal/v1/courses/lookup`) |
| Catalog ASP.NET Core | internal lookup |
| Npgsql / EF | order, outbox, enrollment writes |
| MassTransit | `OrderCompleted` publish + consumers (Catalog, Review, Notification) |

Correlation: response header `X-Correlation-Id` matches the Serilog property on every log line in that request.

**Metrics to spot after checkout / cache traffic:**

- `kursora.orders.completed`
- `kursora.orders.payment_failed`
- `kursora.catalog.cache.hits` / `kursora.catalog.cache.misses` (hit a course detail twice with `CatalogDemo:SlowQueryMs` > 0)

---

## 2. Load balancing — scale Catalog to 2

Catalog has no fixed `container_name` or host port so it can scale. Each replica registers in Consul
with its container hostname (not the shared DNS name `catalog-service`), so YARP RoundRobin has two
distinct destinations. Responses carry `X-Instance-Id: {hostname}`.

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=2 --no-recreate
```

Wait ~15 s, then confirm two healthy `catalog-service` instances in Consul (`http://localhost:8500`).

```bash
for i in 1 2 3 4 5 6; do
  curl -sI http://localhost:5000/catalog/api/v1/courses | tr -d '\r' | grep -i x-instance-id
done
```

**Expected:** at least two different `X-Instance-Id` values alternating (RoundRobin). Direct host port
`5102` is intentionally not published when scaling.

Scale back:

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=1 --no-recreate
```

---

## 3. Catalog down during checkout → circuit breaker → 503

```bash
docker compose -f deploy/docker-compose.yml stop catalog-service
```

Call checkout several times (same student, new `Idempotency-Key` each time; cart must still have items).
Ordering’s Catalog client uses Polly (`AddStandardResilienceHandler`): after enough failures the breaker
opens.

**Expected:**

- HTTP **503**
- Body envelope: `responseCode` for service unavailable, message about the catalog being temporarily unavailable
  (e.g. `Course catalog is temporarily unavailable.`)
- Gateway and Ordering stay up; Consul shows catalog instances failing/removed within ~15–60 s

Restore:

```bash
docker compose -f deploy/docker-compose.yml start catalog-service
```

Wait until Catalog is healthy in Consul, then checkout succeeds again (breaker cool-down ~15 s).

---

## 4. RabbitMQ down then up → outbox delivers later

Use a path that publishes through the EF outbox (e.g. successful checkout → `OrderCompleted`, or
register a user → `UserRegistered`).

```bash
docker compose -f deploy/docker-compose.yml stop rabbitmq
```

Trigger checkout (or registration). The DB commit and outbox row succeed; the broker is unreachable so
MassTransit cannot dispatch yet.

**Expected while RabbitMQ is down:**

- HTTP checkout can still return success (outbox stored the message with the order)
- RabbitMQ UI unreachable; consumer services log connection / receive failures
- Notification / Mailpit do **not** get the new message yet

```bash
docker compose -f deploy/docker-compose.yml start rabbitmq
```

**Expected after RabbitMQ is healthy again:**

- Outbox dispatcher publishes the pending message(s)
- Notification consumer runs; email appears in Mailpit; in-app notification is listed
- Catalog/Review consumers update enrollment count / enrollment records as applicable

---

## 5. Notification down → messages wait in the queue

```bash
docker compose -f deploy/docker-compose.yml stop notification-service
```

Run a successful checkout. In RabbitMQ UI (`http://localhost:15672`) open Queues — the Notification
endpoint queue for `OrderCompleted` (MassTransit naming: service-prefixed consumer queue) shows
**Ready** message count increasing; messages are not lost.

**Expected:**

- Ordering, Catalog, Review continue; checkout HTTP succeeds
- No new row/email from Notification while it is stopped
- Queue depth > 0 for the Notification consumer queue

```bash
docker compose -f deploy/docker-compose.yml start notification-service
```

**Expected:** Notification drains the queue; Mailpit shows the order email; `GET /notifications/api/v1/notifications` lists the in-app item.

---

## 6. Security pass checklist (rules/10)

| Check | How to verify | Expected |
|---|---|---|
| Secrets not in base config | `appsettings.json` connection strings have empty `Password=`; real values from `deploy/.env` (gitignored) or `appsettings.Development.json` / user-secrets for IDE | No production secrets in git; `.env.example` is placeholders only |
| Rate limits | Burst `POST /identity/api/v1/auth/login` (>10/min from one IP) via gateway | **429** + envelope `Too many requests...` |
| Internal path block | `GET http://localhost:5000/catalog/internal/v1/courses/lookup` | **404** (gateway `BlockInternalPathsMiddleware`); Ordering still reaches Catalog on the Docker network |
| Cookie flags | Login via frontend (`http://localhost:3000`); DevTools → Application → Cookies | `kursora_at` / `kursora_rt`: `HttpOnly`, `SameSite=Lax`, `Secure` only when `NODE_ENV=production` |

---

## Reset

```bash
docker compose -f deploy/docker-compose.yml down -v
docker compose -f deploy/docker-compose.yml up --build -d
```
