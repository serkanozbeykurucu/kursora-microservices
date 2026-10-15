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