# Kursora

Online course marketplace built with a microservices architecture — .NET 11, Clean Architecture, YARP, Consul, RabbitMQ (MassTransit), PostgreSQL, Redis, OpenTelemetry and a Next.js frontend (Phase 7+).

## Services

| Service | Purpose | Host port |
|---|---|---|
| Identity | Registration, login, tokens, user management (ASP.NET Core Identity) | 5101 |
| Catalog | Courses, categories, curriculum, search (cached) | via gateway (scalable) |
| Ordering | Cart, checkout, orders, enrollments | 5103 |
| Review | Ratings & reviews | 5104 |
| Notification | Email + in-app notifications | 5105 |
| Gateway | Single entry point (YARP + Consul) | 5000 |

## Prerequisites

- Docker Desktop (or Docker Engine + Compose v2)
- .NET 11 SDK (for IDE runs / tests)
- Copy env file once: `cp deploy/.env.example deploy/.env`
- Host ports `5000`, `5101`, `5103–5105`, `5432`, `6379`, `5672`, `8500`, etc. free (stop other stacks that bind them first)

## Quick start (full stack)

From the repository root:

```bash
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml up --build
```

Wait until `gateway` and `frontend` are healthy, then open:

| URL | What |
|---|---|
| http://localhost:3000 | Next.js frontend (BFF) |
| http://localhost:5000 | API gateway (public entry) |
| http://localhost:5101/swagger | Identity (direct) |
| http://localhost:5104/swagger | Review (direct) |
| http://localhost:8500 | Consul (registry + KV) |
| http://localhost:15672 | RabbitMQ (guest/guest) |
| http://localhost:18888 | Aspire Dashboard (traces, logs, metrics) |
| http://localhost:8025 | Mailpit (emails) |

Catalog is not published on host port `5102` (so it can scale). Reach it through the gateway
(`/catalog/...`) or the Docker network.

Frontend locally (gateway already running):

```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev
```

Seed users (password `Passw0rd!`): `admin@kursora.dev`, `ayse.instructor@kursora.dev`, `student1@kursora.dev`.

Stop and reset volumes:

```bash
docker compose -f deploy/docker-compose.yml down -v
```

## Infra only (services from the IDE)

```bash
docker compose -f deploy/docker-compose.infra.yml up -d
dotnet run --project src/Services/Identity/Kursora.Identity.Api
# … then Catalog, Ordering, Review, Notification, Gateway
```

Host-run services register in Consul with `Address=localhost` and `HealthCheckAddress=host.docker.internal` (see each `appsettings.Development.json`).

## Build & test

```bash
dotnet build Kursora.slnx
dotnet test Kursora.slnx
```

## Postman / Newman

Import [`postman/Kursora.postman_collection.json`](postman/Kursora.postman_collection.json) and
[`postman/Kursora.local.postman_environment.json`](postman/Kursora.local.postman_environment.json)
into Postman. The **Demo scenario** folder logs in as seed users, stores tokens and ids in the
environment, then runs cart → checkout → review → notifications.

With the full stack up (`docker compose -f deploy/docker-compose.yml up --build`):

```bash
npx --yes newman run postman/Kursora.postman_collection.json \
  -e postman/Kursora.local.postman_environment.json \
  --folder "Demo scenario"
```

## Manual smoke check (purchase → review → rating)

1. Login as `student1@kursora.dev` via `POST http://localhost:5000/identity/api/v1/auth/login`.
2. List courses: `GET http://localhost:5000/catalog/api/v1/courses`.
3. Add a course to cart and checkout via Ordering (`/ordering/api/v1/...`). Confirm order email in Mailpit.
4. Create a review: `POST http://localhost:5000/reviews/api/v1/reviews` with `{ courseId, rating, comment }`.
5. Confirm Catalog shows the new average: `GET http://localhost:5000/catalog/api/v1/courses/{id}` (`averageRating` / `ratingCount`).
6. Confirm Consul lists `identity-service`, `catalog-service`, `ordering-service`, `review-service`, `notification-service`, `gateway-service` as healthy.

## Observability & failure drills

- Aspire Dashboard: `http://localhost:18888` — one checkout should show a single trace across
gateway → ordering → catalog → MassTransit consumers.
- Scale Catalog and watch `X-Instance-Id` alternate:

```bash
docker compose -f deploy/docker-compose.yml up -d --scale catalog-service=2 --no-recreate
```

- Step-by-step breaker / outbox / queue drills: [`docs/demo/failure-drills.md`](docs/demo/failure-drills.md).
