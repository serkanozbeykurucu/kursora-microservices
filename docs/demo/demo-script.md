# Live demo script (15 minutes)

Exact clicks and commands for the Phase 12 presentation. Run every shell command from the
**repository root**. Prefer the Next.js UI for the happy path; use curl / Postman only as a
fallback or for the resilience drills.

Companion drills (longer variants): [`failure-drills.md`](failure-drills.md).

---

## Before you start (T−10 min, not on stage)

| Check | URL / command | Pass when |
|---|---|---|
| Stack healthy | `docker compose -f deploy/docker-compose.yml ps` | All services `Up` / healthy |
| Frontend | http://localhost:3000 | Home loads |
| Gateway | http://localhost:5000/catalog/api/v1/courses | JSON list of courses |
| Consul | http://localhost:8500 | Six+ healthy services |
| Aspire | http://localhost:18888 | Traces page opens |
| Mailpit | http://localhost:8025 | Inbox empty or clearable |
| RabbitMQ | http://localhost:15672 (guest/guest) | Management UI opens |

**Browser tabs to pre-open (left → right):** Frontend · Mailpit · Aspire · Consul · terminal.

**Seed users** (password `Passw0rd!`): `ayse.instructor@kursora.dev`, `student1@kursora.dev`,
`admin@kursora.dev`. For registration, invent a unique email each run
(e.g. `demo.student.<n>@kursora.dev`).

**Card numbers:** success `4111111111111111` · forced failure `4111111111110000`.

---

## Timing overview

| Min | Step | Concept shown |
|---|---|---|
| 0:00–0:45 | 0. Reset / confirm | Containers |
| 0:45–2:00 | 1. Register | Identity + event → Notification |
| 2:00–5:00 | 2. Instructor publishes | Catalog CRUD + `CoursePublished` |
| 5:00–8:00 | 3. Student buys + Mailpit | Ordering, sync Catalog call, events |
| 8:00–9:15 | 4. Review updates rating | Local projection + `CourseRatingUpdated` |
| 9:15–10:30 | 5. Aspire trace | Distributed tracing |
| 10:30–11:45 | 6. Consul `Payment:FailureRate` | Centralized config hot reload |
| 11:45–13:30 | 7. Catalog down → 503 | Polly circuit breaker |
| 13:30–15:00 | 8. Scale Catalog | Discovery + load balancing |

If you run late, **skip step 1** (use seed student) and keep steps 6–8 — those are the volunteer concepts.

---

## Step 0 — Reset (0:45)

**Say:** “Clean volumes so seed data and Consul KV start from a known state.”

```bash
docker compose -f deploy/docker-compose.yml down -v
docker compose -f deploy/docker-compose.yml up --build -d
```

Wait until Catalog answers through the gateway (~60–90 s after first build; faster on warm images):

```bash
curl -s -o /dev/null -w "%{http_code}" http://localhost:5000/catalog/api/v1/courses
```

**Expected screen:** HTTP `200`. Consul Services tab shows `identity-service`, `catalog-service`,
`ordering-service`, `review-service`, `notification-service`, `gateway-service` all passing.

**Fallback:** If build is slow, skip `down -v` on stage — reset the night before and only run
`docker compose -f deploy/docker-compose.yml up -d`. If a single service is unhealthy, restart it:
`docker compose -f deploy/docker-compose.yml restart <service>`.

---

## Step 1 — Registration (1:15)

**UI:** http://localhost:3000/register

1. Full name: `Demo Student`
2. Email: `demo.student.<timestamp>@kursora.dev` (must be unique)
3. Password: `Passw0rd!`
4. Role: **Student**
5. Submit → land on home / login success

**Expected screen:** Logged-in navbar (avatar / notifications). Within ~5 s, Mailpit shows a
**welcome** email; Aspire may show a short Identity → RabbitMQ → Notification trace.

**Fallback:** Skip registration. Log in as `student1@kursora.dev` / `Passw0rd!` at `/login`.
Explain that `UserRegistered` still fires for new accounts; seed users already exist from Development seeding.

---

## Step 2 — Instructor publishes a course (3:00)

**UI:** Log out → http://localhost:3000/login as `ayse.instructor@kursora.dev` / `Passw0rd!`

1. Open **Instructor** → **New course** (`/instructor/courses/new`)
2. Title: `Live Demo: Docker Compose`
3. Short description + price (e.g. `49.99`), category, level Beginner
4. Save → open the course editor
5. Add **one section** (e.g. `Getting started`) with **one lesson** (e.g. `Hello containers`)
6. Click **Publish**

**Expected screen:** Course status **Published**. Course appears under `/courses` search.
Mailpit receives a **Course published** email to the instructor.
Consul still healthy; RabbitMQ queue `notification-course-published` briefly shows activity.

**Fallback:** If the editor misbehaves, publish via Postman/curl as the instructor token, or pick an
already-published seed course and say “we published earlier; same `CoursePublished` event.”
Do **not** invent a second instructor account unless registration as Instructor worked in rehearsal.

---

## Step 3 — Student buys the course + Mailpit (3:00)

**UI:** Log out → log in as the student from step 1 (or `student1@kursora.dev`).

1. Open `/courses` → open the published course (or any seed course the student does not own)
2. **Add to cart** → `/cart`
3. **Checkout** → card `4111111111111111` → confirm
4. Success page / order confirmation
5. Switch to **Mailpit** (http://localhost:8025) → open the order confirmation email
6. Optionally: `/my-courses` shows the enrollment; `/notifications` shows the in-app item

**Expected screen:** Checkout success; Mailpit email lists course title(s) and total; cart empty;
`/my-courses` contains the course.

**Fallback:**

- Card ending `0000` → payment failed email (use only if you want to show failure; then retry with `1111`).
- UI checkout fails → curl (PowerShell-friendly idempotency key):

```powershell
# After login via UI or POST /identity/api/v1/auth/login — paste access token
$token = "<access-token>"
$courseId = "<published-course-guid>"
$idem = "demo-" + [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()

curl.exe -s -X POST http://localhost:5000/ordering/api/v1/cart/items `
  -H "Authorization: Bearer $token" -H "Content-Type: application/json" `
  -d "{`"courseId`":`"$courseId`"}"

curl.exe -s -X POST http://localhost:5000/ordering/api/v1/checkout `
  -H "Authorization: Bearer $token" -H "Content-Type: application/json" `
  -H "Idempotency-Key: $idem" `
  -d "{`"cardNumber`":`"4111111111111111`"}"
```

- No email yet → wait 5–10 s (outbox dispatch). Check RabbitMQ queues; if empty and Mailpit empty,
  show Notification inbox via UI instead and move on.

---

## Step 4 — Review updates the rating (1:15)

**UI:** Still as student → `/my-courses/[id]` (the course just bought).

1. Wait ~2–3 s after purchase (Review’s `EnrollmentRecord` is eventual)
2. Submit rating **5** + short comment `Great live demo course`
3. Open the public course detail `/courses/[id]` → rating summary shows average / count
4. Optional: refresh course list — `averageRating` / `ratingCount` updated after Catalog consumes
   `CourseRatingUpdated`

**Expected screen:** Review accepted; course detail rating summary non-zero (or increased).

**Fallback:** If “not enrolled” / 422 — wait 5 s and retry (event lag). If still failing, create the
review via Postman against `/reviews/api/v1/reviews`. If Catalog cache still shows old rating, hard
refresh or open a different browser tab; mention HybridCache TTL / tag invalidation.

---

## Step 5 — Trace in Aspire (1:15)

**UI:** http://localhost:18888 → **Traces**

1. Filter by `ordering-service` or `gateway-service`
2. Open the most recent **checkout** / `POST .../checkout` trace from step 3

**Expected screen:** One distributed trace spanning roughly:

| Span area | Meaning |
|---|---|
| Gateway | inbound `/ordering/.../checkout` |
| Ordering | checkout handler |
| Ordering → Catalog HttpClient | `internal/v1/courses/lookup` |
| Catalog | internal lookup |
| Npgsql / EF | order, enrollments, outbox |
| MassTransit | `OrderCompleted` + consumers (Review, Notification, Catalog) |

Point at `X-Correlation-Id` on a gateway response (DevTools Network) matching log scopes if asked.

**Fallback:** If the checkout span is missing, run one more successful checkout and refresh Traces.
If Aspire is down: `docker compose -f deploy/docker-compose.yml restart aspire-dashboard` and skip
deep span walk — show Serilog console logs with correlation id instead.

**Metrics call-out (10 s):** Metrics view → `kursora.orders.completed`,
`kursora.catalog.cache.hits` / `.misses` (if you hit course detail twice earlier).

---

## Step 6 — Consul hot-reload `Payment:FailureRate` (1:15)

**UI:** http://localhost:8500 → **Key/Value** → `kursora/ordering-service`

1. Show current JSON (`Payment.FailureRate` is `0`)
2. Edit to:

```json
{
  "Payment": {
    "FailureRate": 1.0
  }
}
```

3. Save — **do not restart** Ordering
4. As student: add a cheap/seed course to cart (or any course not already owned) → checkout with
   `4111111111111111`
5. **Expected:** payment failure response / failure screen; Mailpit **payment failed** email
6. Set `FailureRate` back to `0.0` and save

**Say:** “Centralized configuration via Consul KV and `IOptionsMonitor` — no redeploy.”

**Fallback:** If KV editor is awkward, PUT via API:

```bash
curl -s -X PUT http://localhost:8500/v1/kv/kursora/ordering-service \
  -d "{\"Payment\":{\"FailureRate\":1.0}}"
```

If checkout still succeeds after ~5 s, trigger one more attempt (options cache). If hot reload
clearly broken in rehearsal, demonstrate forced failure with card `4111111111110000` and still
mention Consul KV as the intended demo path.

---

## Step 7 — Catalog failure drill (1:45)

**Terminal:**

```bash
docker compose -f deploy/docker-compose.yml stop catalog-service
```

1. Student checkout again (cart must have items; new attempt / new `Idempotency-Key` if using curl)
2. Call checkout **several times** (~5+) so Polly’s breaker can open

**Expected screen / response:**

- HTTP **503**
- Envelope message along the lines of `Course catalog is temporarily unavailable.`
- Gateway, Ordering, Consul UI still up; Catalog instance fails / leaves passing set within ~15–60 s

**Restore before the next step:**

```bash
docker compose -f deploy/docker-compose.yml start catalog-service
```

Wait until Catalog is healthy in Consul (~15 s breaker cool-down), confirm one successful course list
through the gateway.

**Fallback:** If breaker does not open in time, one 503 / timeout is enough — narrate retry + circuit
breaker from the architecture slide. Do **not** leave Catalog stopped into step 8.

---

## Step 8 — Scale Catalog (1:30)

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=2 --no-recreate
```

1. Wait ~15 s → Consul: **two** healthy `catalog-service` instances (different service ids / hosts)
2. Show round-robin:

```bash
# Git Bash / WSL
for i in 1 2 3 4 5 6; do
  curl -sI http://localhost:5000/catalog/api/v1/courses | tr -d '\r' | grep -i x-instance-id
done
```

```powershell
# PowerShell
1..6 | ForEach-Object {
  curl.exe -sI http://localhost:5000/catalog/api/v1/courses |
    Select-String -Pattern "x-instance-id" -CaseSensitive:$false
}
```

**Expected screen:** At least two distinct `X-Instance-Id` values alternating (YARP RoundRobin).
Host port `5102` is not published when scaling — traffic goes through the gateway only.

**Scale back after applause (or after the talk):**

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=1 --no-recreate
```

**Fallback:** If only one instance appears, wait another 15 s and refresh Consul. If headers do not
alternate, hit the gateway from the host (not from inside a container) and confirm both instances are
`passing` in Consul. Screenshot from rehearsal is acceptable as backup evidence.

---

## After the demo (off-stage)

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=1 --no-recreate
# Optional full wipe:
# docker compose -f deploy/docker-compose.yml down -v
```

Reset Consul payment rate to `0.0` if you left it at `1.0`.

---

## Emergency ladder

| Symptom | Immediate action |
|---|---|
| Frontend blank | Use gateway + Postman **Demo scenario** folder / Newman |
| Auth broken | Seed login; skip registration |
| No events / no email | Show RabbitMQ queues + Aspire; narrate outbox |
| Aspire empty | Restart aspire-dashboard; show logs |
| Catalog still down | `start catalog-service` before Q&A |
| Total stack death | Play the pre-recorded backup video |

**Newman backup path** (stack must be up):

```bash
npx --yes newman run postman/Kursora.postman_collection.json \
  -e postman/Kursora.local.postman_environment.json \
  --folder "Demo scenario"
```

---

## Slide outline

Target: ~10–12 slides + live demo. Keep architecture on one slide; do not paste the whole report.

### 1. Title

- **Kursora** — online course marketplace as microservices
- Course: *Microservices-based web application development*, Vizja University
- Stack one-liner: .NET 11 · YARP · Consul · RabbitMQ · Next.js · docker-compose

### 2. Problem

- Udemy-like domain: courses, cart/checkout, reviews, notifications
- Why not one monolith for this course? Boundaries map to required concepts (discovery, gateway,
  sync + async communication, containers)
- Constraints: local docker-compose only; deadline-driven scope (ADR-013)

### 3. Goals & requirement coverage

- Six required concepts covered (CRUD, persistence/cache, discovery, gateway, inter-service, containers)
- Volunteer concepts called out: config, auth, resilience, tracing, events, load balancing, tests, …
- E-commerce module mapping: Course↔Product, Ordering↔Order/Cart, Review↔Review/Rating, Identity↔User

### 4. Architecture (system context)

- Diagram from `docs/01-architecture.md` §2 (Browser → Next.js BFF → YARP → five services)
- Sync only Ordering → Catalog (Polly); everything else via MassTransit / RabbitMQ
- Infra strip: PostgreSQL (DB per service), Redis, Consul, Aspire, Mailpit

### 5. Inside a service

- Clean Architecture quartet: Domain / Application / Infrastructure / Api
- Flow: Controller → Service → Repository → DbContext
- Shared plumbing only: `Kursora.Core`, `EventBus.Messages`, `Api.Common`

### 6. Purchase flow (bridge into live demo)

- Sequence: checkout → Catalog lookup → payment → outbox transaction → `OrderCompleted` fan-out
  (Review enrollment, Notification email, Catalog enrollment count)
- One slide, then **switch to the browser** for steps 0–5 of this script

### 7. Live demo (title card)

- “End-to-end on stage” — registration → publish → buy → Mailpit → review → Aspire
- Presenter follows **this document**; audience watches the UIs

### 8. Resilience & ops demos

- After the happy path: Consul `Payment:FailureRate` hot reload
- Catalog stop → 503 / circuit breaker
- `--scale catalog-service=2` + `X-Instance-Id`
- Optional verbal mention (time permitting): outbox when RabbitMQ is down; queue depth when
  Notification is down — details in `failure-drills.md`

### 9. Design decisions (pick 4–5)

- ADR-001 .NET vs Spring (concept mapping)
- ADR-003/004 Consul + YARP
- ADR-005 MassTransit 8 + outbox
- ADR-006 ASP.NET Core Identity (no hand-rolled auth)
- ADR-009 sync Catalog call + Polly
- ADR-010 Review local enrollment projection
- ADR-011 Aspire / OpenTelemetry

### 10. Testing & evidence

- Unit + Testcontainers integration + NetArchTest architecture tests
- Postman / Newman **Demo scenario**
- Screenshots: Consul, RabbitMQ, Aspire trace, Mailpit, UI

### 11. Lessons learned

- Database-per-service forces events or explicit internal APIs — no silent joins
- Outbox removes “saved but not published” divergence
- Sync dependency on Catalog is the real availability trade-off (503 is honest)
- Pin licences early (AutoMapper 14, FluentAssertions 7, MassTransit 8)
- Observability first: one checkout = one trace sells the architecture

### 12. Limitations & next steps

- Local compose only; cloud deferred
- Eventual consistency on reviews / counts
- Mock payment + Mailpit
- Possible evolution: price replica in Ordering; production OTLP backend

### 13. Q&A

- Links: repo, `docs/report/report.md`, this demo script, `failure-drills.md`

---

## Rehearsal checklist

- [ ] Full reset + warm start timed (know the wait)
- [ ] Happy path twice without notes
- [ ] FailureRate edit + Catalog stop + scale once each
- [ ] Backup video recorded (screen + voice)
- [ ] Newman Demo scenario green as last resort
- [ ] Consul KV left at `FailureRate: 0.0` after practice
