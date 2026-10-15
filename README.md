# Kursora

Online course marketplace built with a microservices architecture — .NET 10, Clean Architecture, YARP, Consul, RabbitMQ (MassTransit), PostgreSQL, Redis, OpenTelemetry and a Next.js frontend.

## Services
| Service | Purpose |
|---|---|
| Identity | Registration, login, tokens, user management (ASP.NET Core Identity) |
| Catalog | Courses, categories, curriculum, search (cached) |
| Ordering | Cart, checkout, orders, enrollments |
| Review | Ratings & reviews |
| Notification | Email + in-app notifications |
| Gateway | Single entry point (YARP + Consul) |
| Frontend | Next.js storefront, student/instructor/admin areas |

## Quick start
```bash
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml up --build
```

| URL | What |
|---|---|
| http://localhost:3000 | Frontend |
| http://localhost:5000 | API gateway |
| http://localhost:8500 | Consul (registry + config) |
| http://localhost:15672 | RabbitMQ (guest/guest) |
| http://localhost:18888 | Aspire Dashboard (traces, logs, metrics) |
| http://localhost:8025 | Mailpit (emails) |

Seed users (password `Passw0rd!`): `admin@kursora.dev`, `ayse.instructor@kursora.dev`, `student1@kursora.dev`.

## Documentation
| Doc | Content |
|---|---|
| [01 Architecture](docs/01-architecture.md) | System overview, stack, layers, communication, discovery, gateway, security, caching, observability, ports |
| [02 Services](docs/02-services.md) | Entities, endpoints, rules for every service and the frontend |
| [03 Contracts](docs/03-contracts.md) | Integration events, queues, internal API, response envelope, Consul KV |
| [04 Decisions](docs/04-decisions.md) | Architecture decision records |
| [05 Roadmap](docs/05-roadmap.md) | Phases, tasks, acceptance criteria, starter prompts |
| [06 Cursor prompts](docs/06-cursor-prompts.md) | Copy-paste Cursor Agent prompts per phase + reusable prompts |
| [Coding rules](docs/rules/00-index.md) | 19 rule files: architecture, naming, entities, repositories, services, DTOs, controllers, responses, clean code, security, query performance, logging, config, testing, review, refactor pass, data integrity, git, messaging |
