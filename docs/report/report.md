# Kursora: an online course marketplace built with microservices

|             |                                                                                                        |
| ----------- | ------------------------------------------------------------------------------------------------------ |
| Author      | Serkan Özbey Kurucu                                                                                    |
| Context     | Project for the *Microservices-based web application development* course, Vizja University             |
| Source code | https://github.com/serkanozbeykurucu/kursora-microservices                                             |
| Stack       | .NET 11, ASP.NET Core, YARP, Consul, RabbitMQ (MassTransit), PostgreSQL, Redis, OpenTelemetry, Next.js |

---

## Contents

1. Introduction
2. Architecture
3. Services
4. Communication flows
5. Testing
6. Running the system
7. Limitations and future work
8. Conclusion

---

## 1. Introduction

Kursora is an online course marketplace, similar to Udemy. Instructors create courses made of sections and lessons and publish them. Students search the catalogue, put courses in a cart, pay with a mock payment provider and then get access to what they bought. Students who own a course can rate and review it. Admins manage users and categories.

The domain uses only a few words:

- A *course* is the product.
- An *enrollment* means a user owns a course after a paid order.
- An *instructor* creates courses, a *student* buys and reviews them, and an *admin* manages users and categories.

The backend has five microservices: Identity, Catalog, Ordering, Review and Notification. A YARP gateway is the single entry point, and a Next.js app is the frontend. The whole system runs on one machine with docker-compose.

I built the project to work through the problems that appear when one application is split into services. How does a service find another one? What happens to a purchase when the catalog is down? How do you keep an event from getting lost between a database write and a message broker? How do you follow one request across six processes? The rest of this report describes the answers I chose and the trade-offs behind them.

---

## 2. Architecture

### 2.1 System context

All public traffic comes in through the Next.js frontend. Tools such as Postman can also call the YARP gateway directly. The frontend works as a backend-for-frontend (BFF): it keeps the tokens in `httpOnly` cookies and calls the gateway from the server. The gateway gets the addresses of service instances from Consul and forwards each request. There is only one synchronous HTTP call between services (Ordering to Catalog). Everything else goes through integration events on RabbitMQ.

![Kursora system architecture](images/architecture.png)

*Figure: System architecture. Blue arrows are HTTP calls, dashed arrows are events through RabbitMQ.*

### 2.2 Services at a glance

| Service | Responsibility | Owns data | Publishes | Consumes |
|---|---|---|---|---|
| Identity | Registration, login, bearer and refresh tokens (ASP.NET Core Identity), user CRUD (admin), profile | `identity_db` | `UserRegistered`, `UserDeleted` | none |
| Catalog | Categories, courses, sections, lessons; search and filtering; cached reads | `catalog_db` + Redis | `CoursePublished` | `CourseRatingUpdated`, `OrderCompleted` |
| Ordering | Cart, checkout, mock payment, orders, enrollments | `ordering_db` | `OrderCompleted`, `OrderPaymentFailed` | `UserDeleted` |
| Review | Ratings and reviews, rating aggregation, local copy of enrollments | `review_db` | `CourseRatingUpdated` | `OrderCompleted`, `UserDeleted` |
| Notification | Email (through Mailpit) and an in-app inbox per user | `notification_db` | none | `UserRegistered`, `OrderCompleted`, `OrderPaymentFailed`, `CoursePublished` |
| Gateway | Single entry point, routing, rate limiting, blocking internal paths | none | none | none |

### 2.3 Technology stack

| Concern | Choice |
|---|---|
| Runtime | .NET 11, C# 15; `global.json` pins the SDK |
| API style | ASP.NET Core controllers that return one `Response` / `Response<T>` envelope; a global filter copies `ResponseCode` to the HTTP status |
| API versioning | `Asp.Versioning.Mvc`, route `api/v{version:apiVersion}/[controller]` |
| Persistence | EF Core and Npgsql on PostgreSQL 17; generic repository; soft delete and audit fields set in `SaveChangesAsync` |
| Identifiers | `Guid` values from `Guid.CreateVersion7()` |
| Mapping and validation | AutoMapper 14.0.0 with `ProjectTo` for reads; FluentValidation called directly inside services |
| Cache | `HybridCache` (in-memory L1, Redis L2) with tag-based invalidation, in Catalog |
| Messaging | MassTransit 8 on RabbitMQ with the EF Core outbox and inbox |
| Service discovery | Consul, with self-registration and HTTP health checks |
| Gateway | YARP with a small custom destination provider that reads Consul |
| Synchronous HTTP | Typed `HttpClient` behind an Application port, a Consul resolving handler and `Microsoft.Extensions.Http.Resilience` (Polly v8) |
| Authentication | ASP.NET Core Identity with its built-in API endpoints; one Data Protection key ring shared in Redis |
| Configuration | `appsettings`, Consul KV with hot reload through `IOptionsMonitor`, environment variables |
| Logs, traces, metrics | Serilog and OpenTelemetry, exported over OTLP to the .NET Aspire Dashboard |
| Email | MailKit to Mailpit, behind an `IEmailSender` port |
| Testing | xUnit, Moq, FluentAssertions 7.2.0, Testcontainers, NetArchTest |
| Frontend | Next.js (App Router), TypeScript, Tailwind CSS, shadcn/ui, react-hook-form, zod |
| Containers | Multi-stage Dockerfile per service, docker-compose |
| Package management | Central Package Management (`Directory.Packages.props`) |

AutoMapper, FluentAssertions and MassTransit are pinned to their last open-source versions. Newer major versions of all three need a commercial licence.

### 2.4 Layers inside each service

Every service except the gateway has four projects in Clean Architecture style: `Kursora.{Service}.Domain`, `.Application`, `.Infrastructure` and `.Api`. A request always takes the same path: controller, then `I{Name}Service`, then `I{Name}Repository`, then `DbContext`. There are no shortcuts.

- Domain depends on nothing. Entities are plain data.
- Application holds the DTOs, the service and repository interfaces, the services with all business rules, AutoMapper profiles, validators, and ports to the outside world (`IEventPublisher`, `ICatalogClient`, `IEmailSender`, `IPaymentGateway`, `ICacheService`).
- Infrastructure implements those ports and the repositories. It also holds the `DbContext`, migrations, MassTransit consumers and publisher, typed HTTP clients and the cache.
- Api contains the controllers and wires everything together.

I kept the business logic in plain services instead of MediatR handlers or rich domain models. For services of this size, one service class per area is easier to read and to test, and it avoids an extra file for every endpoint.

Architecture tests check the dependency rules (Section 5.4). Shared code lives in three small libraries:

- `Kursora.Core`: the response envelope, paging, exceptions, constants, settings and `UserUtility`.
- `Kursora.EventBus.Messages`: integration events and queue names.
- `Kursora.Api.Common`: the `AddKursora...()` and `UseKursora...()` extensions for Serilog, OpenTelemetry, versioning, Swagger, authentication, health checks, Consul registration, MassTransit defaults, and the correlation-id, error-handling and security-header middleware.

Services share no entities, databases or DTOs.

### 2.5 Data ownership

Each service owns one database, and no service reads another service's database. Locally, the five databases (`identity_db`, `catalog_db`, `ordering_db`, `review_db`, `notification_db`) run on one PostgreSQL 17 server to save memory. `deploy/postgres/init.sql` creates them.

Because of this rule, data that crosses a boundary travels in events. Catalog keeps a copy of the instructor's name, and Review keeps its own `EnrollmentRecord` table. The only other way to get data from another service is an explicit internal API, and there is exactly one of those (Section 4.1).

IDs are Guid v7 values that `SaveChangesAsync` creates when `Id` is empty. A service knows the ID before the insert, so it can put the new ID into an event inside the same transaction. Version 7 Guids are ordered by time, so inserts into the primary-key index stay sequential, much like an identity column.

### 2.6 Ports and local runtime

Inside Docker, every .NET service listens on port 8080 and other containers reach it by its compose service name. The host ports below are for the browser, Postman and runs from the IDE.

| Component | Host port | Notes |
|---|---|---|
| Frontend (Next.js) | 3000 | |
| Gateway | 5000 | the only public API entry |
| Identity | 5101 | direct access, for debugging |
| Catalog | not published | so that it can be scaled; reached through the gateway |
| Ordering | 5103 | |
| Review | 5104 | |
| Notification | 5105 | |
| PostgreSQL | 5432 | one server, five databases |
| Redis | 6379 | |
| RabbitMQ | 5672 / 15672 (UI) | guest/guest in development |
| Consul | 8500 (UI and API) | dev-mode agent |
| Aspire Dashboard | 18888 (UI) / 4317 (OTLP gRPC) | |
| Mailpit | 8025 (UI) / 1025 (SMTP) | |

There are two ways to run the system:

1. Everything in Docker: `docker compose -f deploy/docker-compose.yml up --build`.
2. Infrastructure in Docker and the services from the IDE: `docker compose -f deploy/docker-compose.infra.yml up -d`. The services then register in Consul with `Address=localhost` and `HealthCheckAddress=host.docker.internal`.

### 2.7 Infrastructure components

Redis has two jobs. It is the second-level store of the Catalog `HybridCache`, and it keeps the shared ASP.NET Data Protection key ring that lets every service validate Identity tokens.

Consul is both the service registry and the central configuration store. On start, each service registers under its name (for example `catalog-service`) with the ID `{name}-{hostname}-{port}`, its address, tags, and an HTTP health check on `/health/ready` every 10 seconds. If the check stays critical for one minute, Consul removes the instance. On a clean shutdown the service removes itself. The gateway asks `/v1/health/service/{name}?passing=true` every 5 seconds, and Ordering finds Catalog instances through a `ConsulResolvingHandler`. The KV store holds the JSON documents `kursora/shared` and `kursora/{service-name}`.

I picked Consul over Eureka (through Steeltoe), .NET Aspire service discovery and plain Docker DNS. Docker DNS would route traffic, but there would be no registry to look at. Aspire's discovery is driven by configuration, not by a registry. Consul has a good .NET client, real health checks, a clear UI, and a KV store that also solves central configuration.

![Consul service catalogue with all services healthy and two Catalog instances](images/consul-services.png)

*Figure: Consul service catalogue with all services healthy and two Catalog instances.*

RabbitMQ carries the integration events. MassTransit creates one exchange per message type and one queue per consumer endpoint, named `{service}-{event}` in kebab case. Messages that keep failing end up in `{queue}_error`.

![RabbitMQ management UI with one durable queue per consumer endpoint](images/rabbitmq-queues.png)

*Figure: RabbitMQ management UI with one durable queue per consumer endpoint.*

The standalone .NET Aspire Dashboard receives traces, metrics and logs from every service and from the gateway over OTLP. One container replaces what would otherwise be Jaeger, Prometheus, Grafana and Seq. Since the services only speak OTLP, they can later send their data to any other OTLP backend without code changes.

Mailpit is a fake SMTP server. The Notification service sends mail to it through MailKit on port 1025, and the messages are visible in the Mailpit web UI on port 8025.

### 2.8 API gateway

The YARP gateway is the only public API entry. Routes are static configuration. Clusters and destinations are dynamic and come from Consul.

| Public path | Cluster (Consul service) | Transform |
|---|---|---|
| `/identity/{**rest}` | `identity-service` | remove prefix `/identity` |
| `/catalog/{**rest}` | `catalog-service` | remove prefix `/catalog` |
| `/ordering/{**rest}` | `ordering-service` | remove prefix `/ordering` |
| `/reviews/{**rest}` | `review-service` | remove prefix `/reviews` |
| `/notifications/{**rest}` | `notification-service` | remove prefix `/notifications` |

For example, `GET http://localhost:5000/catalog/api/v1/courses?search=docker` goes to `GET http://<catalog-instance>/api/v1/courses?search=docker`.

The gateway also does the following:

- It balances load round-robin and uses passive health checks.
- It answers 404 for any path that contains `/internal/`.
- It applies a fixed-window rate limiter: 100 requests per minute per client IP in general, and 10 per minute on `/identity/api/v1/auth/*`.
- It adds `X-Correlation-Id` or passes on the one it received.
- It forwards the `Authorization` header as it is. The gateway does not issue tokens; each service validates the token itself.

Ocelot has a built-in Consul provider and would have needed less code. I chose YARP because Microsoft develops it actively, it is fast, and its transforms and load balancing are flexible. The Consul integration is a background service of about 100 lines. I think that is a fair price, because the discovery logic is now explicit and easy to explain.

### 2.9 Security

Authentication uses ASP.NET Core Identity with its built-in API endpoints (`MapIdentityApi`). Identity handles users, password hashing, roles and lockout (five failed logins lock the account for five minutes). There is no hand-written password, login or token code. I preferred this to running Keycloak or Duende IdentityServer, which would add a heavy extra component, and to issuing JWTs by hand, which is the part of an auth service where security mistakes happen most often.

The tokens are Identity bearer tokens, not JWTs. In practice they behave in a similar way. A token is signed and encrypted, and it carries the user ID, email, roles and the `full_name` claim. Every service validates it locally with `AddBearerToken`, without calling Identity, and checks roles itself. The difference is how the token is protected. A JWT is signed with a key that every service must know. A bearer token is protected by the ASP.NET Data Protection key ring, which all services share through Redis. Switching to JWTs later would only touch the Identity service and the shared `AddKursoraAuthentication()` extension.

Other security rules:

- Access tokens last 15 minutes and refresh tokens seven days. Logout updates the user's security stamp, so all refresh tokens of that user stop working. An access token cannot be revoked one by one, which is why it is short-lived.
- The roles are `Student` (default), `Instructor` and `Admin` (seeded only). Ownership checks are guard clauses in the Application services.
- The frontend never shows tokens to JavaScript. They live in `httpOnly` cookies (`Secure` in production, `SameSite=Lax`).
- Input is validated by Identity's password options and by FluentValidation. Errors come back in the `Response` envelope without stack traces.
- Secrets live in a git-ignored `.env` file for compose and in `dotnet user-secrets` for IDE runs. Only `.env.example` is in the repository.

### 2.10 Caching, configuration and observability

Catalog reads go through an `ICacheService` port built on `HybridCache`:

| Data | Key / tag | TTL | Invalidated by |
|---|---|---|---|
| Course detail | `course:{id}`, tag `course:{id}` | 10 min | update, publish, archive, rating update, enrollment count update |
| Course search page | `courses:{hash(query)}`, tag `courses` | 60 s | any course write |
| Categories | `categories`, tag `categories` | 1 h | any category write |

A configurable delay on cache misses (`CatalogDemo:SlowQueryMs`, default 0) makes the effect of the cache easy to see in response times. Hits and misses are counted in the metrics `kursora.catalog.cache.hits` and `kursora.catalog.cache.misses`.

Configuration is read in this order, and the last source wins: `appsettings.json`, `appsettings.{Environment}.json`, Consul KV `kursora/{service-name}`, environment variables, command line. Some values are bound through `IOptionsMonitor<T>` and change without a restart: `Payment:FailureRate`, `CatalogDemo:SlowQueryMs` and `CatalogCache:CourseDetailTtlSeconds`. For example, if you set `Payment:FailureRate` to `1.0` in the Consul UI, the next checkout fails, and no service has to restart.

Services log with Serilog (to the console and to OpenTelemetry) and export traces and metrics with the OpenTelemetry SDK. Instrumentation covers ASP.NET Core, HttpClient, EF Core (Npgsql), MassTransit and Redis. Health-check requests are filtered out of both traces and logs, so they do not hide real traffic. The W3C trace context travels in HTTP headers and in RabbitMQ message headers. That way one checkout becomes one trace that covers the gateway, Ordering, Catalog, RabbitMQ and the consumers in Review, Notification and Catalog. The health endpoints are `/health/live` (the process is up) and `/health/ready` (database, RabbitMQ and Redis where they are used). Every response has an `X-Correlation-Id`, and logs include it as a scope property.

---

## 3. Services

### 3.1 Identity

The Identity service (`identity-service`, port 5101, `identity_db`) mounts the built-in Identity endpoints under `/api/v1/auth`: login, refresh, email confirmation, forgot and reset password, and account information. The built-in registration endpoint is turned off, because it cannot set a role or a full name and cannot publish an event. Kursora has its own `POST /api/v1/auth/registration` instead. It uses `UserManager` inside a unit of work to create the user, add the role, add the `full_name` claim and publish `UserRegistered`. If any step fails, the whole registration is rolled back. Users can register only as `Student` or `Instructor`.

The service also offers logout (which updates the security stamp), the current user's profile (`/api/v1/users/me`) and user management for admins (`/api/v1/users`). Deleting a user is a soft delete. It also updates the security stamp and publishes `UserDeleted`. In the Development environment the service seeds one admin, two instructors and three students.

`ApplicationUser` inherits from `IdentityUser<Guid>`. This is a framework dependency inside a domain project, and I accepted it on purpose. The class also implements `IEntity`, so soft delete, audit fields and Guid v7 IDs work the same way as in the other services.

### 3.2 Catalog

The Catalog service (`catalog-service`, `catalog_db` and Redis) manages categories, courses, sections and lessons. It has no published host port, so that compose can run more than one instance. A course has a level (`Beginner`, `Intermediate`, `Advanced`) and a status (`Draft`, `Published`, `Archived`).

Search supports free text, category, level, price range, minimum rating, sorting (`Newest`, `Popular`, `Rating`, `PriceAsc`, `PriceDesc`) and paging. It only returns published courses. The business rules are:

- A course can be published only if it is a draft, has at least one section, and every section has at least one lesson.
- The slug comes from the title and can only change while the course is a draft.
- The instructor is always the signed-in user, never a value from the request body.
- Archived courses disappear from search, but enrolled students can still open them by ID.

Catalog has an internal lookup endpoint (`POST /internal/v1/courses/lookup`). Ordering uses it to get trusted titles, prices and statuses. Catalog consumes `CourseRatingUpdated` and `OrderCompleted` to keep `AverageRating`, `RatingCount` and `EnrollmentCount` up to date, then clears the related cache entries. It publishes `CoursePublished`.

### 3.3 Ordering

The Ordering service (`ordering-service`, port 5103, `ordering_db`) handles the cart, checkout, orders and enrollments. A cart can hold up to 20 courses, with no duplicates. It does not accept the user's own courses or courses the user already owns.

Checkout loads the cart and asks Catalog about all the courses in one call, which Polly protects. It then checks each item: the course exists, it is published, the buyer is not the instructor, and the buyer is not already enrolled. The order uses Catalog's prices, not the prices saved in the cart. After that, the service charges the mock payment provider. The mock fails when the card number ends with `0000`, or at random based on `PaymentSettings.FailureRate`, which can change at runtime.

- On success, the order becomes `Paid`, enrollments are created, the cart is cleared and `OrderCompleted` is published. All of this is saved in one transaction together with the outbox row.
- On failure, the order becomes `PaymentFailed`, `OrderPaymentFailed` is published and the cart stays as it is.

An `Idempotency-Key` header makes it safe to repeat the checkout call. Ordering consumes `UserDeleted` and removes the deleted user's cart, but keeps orders and enrollments.

### 3.4 Review

The Review service (`review-service`, port 5104, `review_db`) stores ratings from 1 to 5 and an optional comment of up to 2000 characters. A user can review a course only if Review has a local `EnrollmentRecord` for that user and course.

That record is a projection built from `OrderCompleted` events, so Review never calls Ordering. This keeps reviews working even when Ordering is down. The cost is eventual consistency: right after a purchase there is a gap of a few hundred milliseconds before the user can write a review. For this feature that is acceptable.

A unique index allows one review per user per course. When a review is created, changed or deleted, the service recalculates the course average and count with one aggregate query and publishes `CourseRatingUpdated`. When `UserDeleted` arrives, the author's reviews are anonymized ("Deleted user"), so the ratings do not change. Public endpoints return the list of reviews and a summary (average, count, distribution).

### 3.5 Notification

The Notification service (`notification-service`, port 5105, `notification_db`) turns events into emails and in-app notifications:

| Event | Email |
|---|---|
| `UserRegistered` | welcome email |
| `OrderCompleted` | order confirmation with the courses and the total |
| `OrderPaymentFailed` | payment failure with the reason |
| `CoursePublished` | email to the instructor |

Each notification stores the event ID in a unique `SourceEventId` column. If RabbitMQ delivers the same event twice, the second insert hits the unique index, and the consumer acknowledges the message without sending a second email. If an email cannot be sent, the consumer throws an exception, MassTransit retries, and in the end the message moves to the `_error` queue. Users can list their notifications, see the unread count and mark a notification as read.

### 3.6 Gateway

The gateway (`Kursora.Gateway`, port 5000) is one project without layers. It contains the YARP configuration with static routes, the `ConsulDestinationProvider` background service that keeps YARP clusters in sync with Consul, and the `BlockInternalPathsMiddleware`. It uses `Kursora.Api.Common` for logging, OpenTelemetry, the correlation ID and its own Consul registration. The rate-limiting policies are also defined here (Section 2.8).

### 3.7 Frontend and BFF

The Next.js frontend (port 3000, App Router, strict TypeScript, Tailwind CSS and shadcn/ui) follows the backend-for-frontend pattern. The browser only talks to Next.js. Server Components and Server Actions call the gateway through `GATEWAY_URL`, which only the server knows, and add the access token from the `kursora_at` cookie. Route handlers under `app/api/auth/{login,register,logout,refresh}` call Identity through the gateway and set or clear the `httpOnly` cookies `kursora_at` and `kursora_rt`.

Since tokens never reach the browser's JavaScript, a cross-site scripting bug cannot steal them, and the gateway barely needs CORS.

Identity tokens are opaque, so the frontend cannot read their expiry time. To solve this, the access-token cookie expires two minutes before the token. `middleware.ts` treats a missing cookie as "refresh now": it calls the refresh endpoint and passes the new token on to the page that is rendering in the same request. The same middleware protects the pages that need a signed-in user.

Each backend service has a typed module that wraps `gatewayFetch()`, which adds the token and unwraps the `Response` envelope. Checkout sends an `Idempotency-Key` that is created once per attempt.

| Route | Content | Access |
|---|---|---|
| `/` | Hero, categories, popular and newest courses | public |
| `/courses` | Search and filters (category, level, price, rating), sorting, paging in the URL | public |
| `/courses/[id]` | Details, curriculum, instructor, rating summary, reviews, "Add to cart" or "Go to course" | public |
| `/login`, `/register` | Forms (choose a role when registering) | public |
| `/cart` | Items, total, remove, checkout button | signed in |
| `/checkout` | Mock card form (a card ending in 0000 fails) and result page | signed in |
| `/orders`, `/orders/[id]` | Order history and details | signed in |
| `/my-courses`, `/my-courses/[id]` | Owned courses, curriculum, write or edit a review | signed in |
| `/notifications` | Inbox, with an unread badge in the navigation bar | signed in |
| `/instructor` | The instructor's own courses in every status | instructor |
| `/instructor/courses/new`, `/instructor/courses/[id]/edit` | Details, price, sections and lessons editor, publish | instructor |
| `/admin/users` | User CRUD | admin |
| `/admin/categories` | Category CRUD | admin |

---

## 4. Communication flows

### 4.1 Synchronous call: Ordering to Catalog

Checkout has to use the real, current prices, so Ordering asks Catalog synchronously. The call is `POST /internal/v1/courses/lookup` with up to 50 course IDs. The response lists `id`, `title`, `price`, `status`, `instructorId` and `thumbnailUrl` for each known course and leaves out unknown IDs. The endpoint needs no token, because only containers on the Docker network can reach it, and the gateway blocks every path with `/internal/` in it. Ordering keeps its own copy of the `CourseLookupDto` in its Application layer.

The call goes through Consul and is protected by Polly (`Microsoft.Extensions.Http.Resilience`):

| Policy | Settings |
|---|---|
| Timeout | 2 s per attempt, 6 s in total |
| Retry | 3 attempts, exponential backoff with jitter, only for temporary errors (5xx, 408, network) |
| Circuit breaker | opens at a 50% failure rate in a 10 s window (at least 5 calls), stays open for 15 s |

When the circuit is open or the call times out, `CatalogClient` returns `ResponseCode.ServiceUnavailable`. Checkout then answers HTTP 503 with the message "Course catalog is temporarily unavailable." The user gets a fast, clear error instead of a request that hangs.

The other option was to keep a copy of the prices inside Ordering and update it with events. That would remove the dependency on Catalog, but it adds a second source of prices that can drift. For this project the protected synchronous call was the simpler choice (see Section 7).

Every service returns `Response` or `Response<T>`, and the global `ResponseCodeStatusFilter` copies `ResponseCode` to the HTTP status. This matters for the flow above. Polly only retries real 5xx responses, and the gateway, the logs and the frontend all see the real status. If every response were HTTP 200 with an error code inside the body, none of them would work correctly.

### 4.2 Asynchronous communication: integration events

When the state of one service changes and other services care about it, the service publishes an integration event with MassTransit 8 on RabbitMQ.

The main risk here is a gap between the database and the broker. For example, the order is saved but `OrderCompleted` is never published, or the other way round. The transactional outbox closes this gap. The event is written to an outbox table in the same database transaction as the state change, and MassTransit delivers it afterwards. Because repository writes save at once, a service publishes the event first and then calls the write method, so the outbox row is committed in the same `SaveChangesAsync`.

Consumers are idempotent. The MassTransit inbox and natural keys, such as the unique `(UserId, CourseId)` constraint, make duplicate deliveries harmless. A failing message is retried 3 times at once and then 3 more times with delays (5 s, 30 s, 2 min). After that it goes to the `_error` queue.

| Event | Fields | Publisher | Consumers |
|---|---|---|---|
| `UserRegistered` | `UserId`, `Email`, `FullName`, `Role` | Identity | Notification |
| `UserDeleted` | `UserId` | Identity | Ordering, Review |
| `CoursePublished` | `CourseId`, `Title`, `InstructorId`, `InstructorName`, `InstructorEmail`, `Price` | Catalog | Notification |
| `OrderCompleted` | `OrderId`, `OrderNumber`, `UserId`, `UserEmail`, `UserFullName`, `Items` (list of `OrderCompletedItem`), `TotalAmount` | Ordering | Review, Notification, Catalog |
| `OrderPaymentFailed` | `OrderId`, `OrderNumber`, `UserId`, `UserEmail`, `Reason` | Ordering | Notification |
| `CourseRatingUpdated` | `CourseId`, `AverageRating`, `RatingCount` | Review | Catalog |

All events are records that inherit from `IntegrationBaseEvent` (`Id`, `CreationDate`). Each consumer endpoint has its own queue, bound to the event's exchange:

| Queue | Consumer |
|---|---|
| `notification-user-registered` | Notification |
| `notification-order-completed` | Notification |
| `notification-order-payment-failed` | Notification |
| `notification-course-published` | Notification |
| `ordering-user-deleted` | Ordering |
| `review-order-completed` | Review |
| `review-user-deleted` | Review |
| `catalog-order-completed` | Catalog |
| `catalog-course-rating-updated` | Catalog |

### 4.3 Purchase flow

A purchase uses both styles of communication. The student starts checkout in the frontend, and the frontend calls the gateway. Ordering looks up the courses in Catalog, charges the mock provider, and saves the order, enrollments, cart changes and outbox row in one transaction. The student gets the response (201 Created) right away. After that, `OrderCompleted` fans out: Review stores an enrollment record, Notification sends the confirmation email, and Catalog increases the enrollment count.

![Checkout sequence](images/checkout-sequence.png)

*Figure: Checkout, step by step. The user gets 201 Created before the event fans out.*

`CheckoutService.CheckoutAsync` follows these steps:

1. Load the user's cart with its items in one query. An empty cart returns `BadRequest` ("Your cart is empty.").
2. Call `ICatalogClient.LookupCoursesAsync` once with all course IDs. `ServiceUnavailable` becomes HTTP 503.
3. Check each item. If any item is invalid, return `UnprocessableEntity` with the course titles and leave the cart as it is.
4. Build the `Order` with Catalog prices and the status `Pending`.
5. Call `IPaymentGateway.ChargeAsync`. If the total is zero, skip the payment.
6. On success, set `Paid` and `PaidAt`, add the enrollments, clear the cart, publish `OrderCompleted`, and save order, enrollments, cart and outbox in one transaction. On failure, set `PaymentFailed` with a reason, publish `OrderPaymentFailed` and save. The cart stays.
7. The `Idempotency-Key` header makes a repeated call safe.

### 4.4 Service discovery and load balancing

The gateway and Ordering both use Consul. The gateway updates its YARP clusters from Consul every 5 seconds through `InMemoryConfigProvider.Update(...)`. In Ordering, the `ConsulResolvingHandler` turns `http://catalog-service/...` into the address of a healthy instance. It picks instances round-robin and caches the list for 5 seconds.

`docker compose up --scale catalog-service=2` starts two Catalog containers, and each registers with its own service ID. The gateway and Ordering both send requests to them in turn. Every service adds an `X-Instance-Id: {hostname}` header to its responses, so you can see which instance answered.

![Eight requests through the gateway alternate between the two Catalog instances (X-Instance-Id)](images/catalog-scaled-instance-id.png)

*Figure: Eight requests through the gateway alternate between the two Catalog instances (X-Instance-Id).*

### 4.5 Observing the flows

All services send structured logs to the same Aspire Dashboard. Each log line shows the service name and instance, and it carries the trace ID of the request that produced it. In the screenshots below, the gateway's "Proxying to" line and Catalog's "responded 200" line have the same trace ID. One click on a log line opens the whole request.

The same screenshots show the Catalog cache at work. Right after start-up, the course list is not in the cache, and Catalog needs about 570 ms to answer. A few minutes later the same request comes from `HybridCache` in about 2.5 ms.

![Aspire Dashboard structured logs right after start-up: cache misses](images/aspire-logs-cache-miss.png)

*Figure: Logs from the gateway and Catalog right after start-up. Course and category reads miss the cache (about 570 ms).*

![Aspire Dashboard structured logs later: cache hits and an Ordering request](images/aspire-logs-cache-hit.png)

*Figure: The same reads later come from the cache (about 2.5 ms). An Ordering request through the gateway is also visible, and every line carries its trace ID.*

The email that the Notification consumer sends can be checked in Mailpit.

![Order confirmation email produced by the Notification consumer, inspected in Mailpit](images/mailpit-order-confirmation.png)

*Figure: Order confirmation email from the Notification consumer, in Mailpit.*

### 4.6 Public HTTP conventions

- Every service serves its API under `/api/v1`, and through the gateway under `/{service}/api/v1/...`.
- JSON uses camelCase. Enums are strings in the API and numbers in the database. Dates are ISO-8601 UTC, and money is a plain decimal.
- Every response uses the envelope `{ responseCode, message, data }`, and the HTTP status always equals `responseCode`.
- List endpoints accept `pageNumber` and `pageSize` (at most 100). They return `items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage` and `hasNextPage`.
- The status codes in use are 200, 201, 400 (validation), 401, 403, 404, 409 (duplicate or concurrency), 422 (business rule), 429 (rate limit at the gateway), 500 and 503 (a dependency is down).

Identity's built-in endpoints are the only exception. They keep their own response shapes and return `ProblemDetails` on errors.

### 4.7 The user's view

The frontend shows the result of these flows to the user.

![Frontend home page](images/frontend-home.png)

*Figure: Home page.*

![Popular courses on the home page, served by Catalog through the gateway](images/frontend-popular-courses.png)

*Figure: Popular courses, served by Catalog through the gateway. The ratings and student counts are seed data.*

![Sign-in page; tokens are stored in httpOnly cookies by the BFF](images/frontend-sign-in.png)

*Figure: Sign-in page. The BFF stores the tokens in httpOnly cookies.*

![Course detail with curriculum and the Add to cart action for a signed-in student](images/frontend-course-detail.png)

*Figure: Course details with the curriculum and the Add to cart button for a signed-in student.*

![Cart held by the Ordering service](images/frontend-cart.png)

*Figure: The cart, stored by the Ordering service.*

![Checkout with the mock payment form](images/frontend-checkout.png)

*Figure: Checkout with the mock payment form.*

![Successful checkout: the order is Paid and the confirmation was sent](images/frontend-checkout-success.png)

*Figure: Successful checkout. The order is Paid and the confirmation has been sent.*

---

## 5. Testing

### 5.1 Test projects and tools

The solution has three kinds of test projects:

```
tests/Kursora.{Service}.Application.Tests/   unit tests for services and domain logic (one per service)
tests/Kursora.{Service}.Api.Tests/           integration tests over HTTP (one per service)
tests/Kursora.ArchitectureTests/             layer and naming rules (whole solution)
```

| Package | Version | Note |
|---|---|---|
| xUnit | latest 2.x | test framework |
| Moq | 4.20.x | mocking |
| FluentAssertions | 7.2.0 | pinned; version 8 and later needs a commercial licence |
| FluentValidation.TestHelper | same as FluentValidation | validator tests |
| Microsoft.AspNetCore.Mvc.Testing | same as .NET | `WebApplicationFactory` |
| Testcontainers (PostgreSql, RabbitMq, Redis) | latest | real infrastructure in tests |
| MassTransit.TestFramework | same as MassTransit 8.x | consumer test harness |
| NetArchTest.Rules | latest | architecture tests |

### 5.2 Unit tests

Most unit tests target the Application services. They mock the repositories and ports that the architecture already defines (`I{Name}Repository`, `IEventPublisher`, `I{Name}Client`, `IEmailSender`, `IPaymentGateway`) and check the returned `ResponseCode` and data. Tests check event publishing directly, for example that `OrderCompleted` is published exactly once. `DbContext` is never mocked. When the logic is mostly a query, an integration test covers it instead.

| Target | Approach |
|---|---|
| Domain logic (for example slug generation) | plain unit tests without mocks |
| Validators | `TestValidate` from FluentValidation.TestHelper |
| AutoMapper profiles | one `AssertConfigurationIsValid()` test per service, plus a test that every request-to-entity map ignores the audit fields |
| Message consumers | MassTransit test harness: the consumer called the service, and a failure leads to a retry |
| Typed HTTP clients | a stub `HttpMessageHandler` that returns 503 makes the client return `ServiceUnavailable` |

Test names follow `{Method}_Should{Outcome}_When{Condition}`. Each test uses Arrange, Act, Assert and checks one outcome. Controllers, DTOs and entities have no unit tests; integration tests cover the controllers. In the Application layer, I aimed to test every branch that returns a different `ResponseCode` rather than to reach a coverage percentage, and every bug fix comes with a regression test. The suite currently has 245 unit tests.

### 5.3 Integration tests

Each service has a `WebApplicationFactory<Program>` with a Testcontainers PostgreSQL database. Services that publish or consume events also get a Testcontainers RabbitMQ. Consul registration is turned off in the `Testing` environment. A test authentication handler creates a user with the claims that `UserUtility` reads (ID, email, role, full name). The Identity tests are different: they log in through the real built-in `/login` endpoint. Every test checks both the HTTP status and the `responseCode` in the body, which must match. In each service, one test checks that the `DbContext` creates the `Id` and sets `CreatedAt` and `IsDeleted`.

| Service | What the tests check |
|---|---|
| Identity | Refresh fails after logout; a student cannot list users (403); a failed role assignment leaves no user behind (the unit of work rolls back) |
| Catalog | Create, search and publish work with a complete curriculum; a draft is hidden from anonymous users; Catalog accepts a token from Identity |
| Ordering | A signed-in user without a cart gets an empty cart; anonymous access returns 401 |
| Review | Empty review pages, course ID validation, not found for a user without a review |
| Notification | Unread count for a new user, and 401 for anonymous calls |

Integration tests need a running Docker engine because of Testcontainers.

### 5.4 Architecture tests

`Kursora.ArchitectureTests` uses NetArchTest and runs against every service. It checks that:

- the Domain project depends on no other Kursora assembly;
- the Application project does not depend on Infrastructure, Api, `Kursora.Api.Common`, MassTransit, Npgsql or `System.Net.Http`;
- the Infrastructure project does not depend on Api;
- no service depends on another service's assemblies;
- `Kursora.Core` and `Kursora.EventBus.Messages` depend on no Kursora assembly;
- controllers end with `Controller`, inherit `ControllerBase` and do not depend on Infrastructure or Domain;
- application services end with `Service` and do not depend on any `DbContext`;
- repositories end with `Repository`, consumers end with `Consumer`, and every `IEntity` lives in `*.Domain.Entities`.

With these 58 tests, a broken layer rule fails the build. Nobody has to catch it in code review.

### 5.5 API tests with Postman and Newman

The repository has a Postman collection (`postman/Kursora.postman_collection.json`) and a local environment (`postman/Kursora.local.postman_environment.json`). They call the public API through the gateway at `http://localhost:5000`. There are folders for Identity, Catalog, Ordering, Review and Notification. The "Demo scenario" folder logs in as the seed users, saves tokens and IDs in environment variables, and then runs cart, checkout, review and notifications in order. With the stack running, you can run the same scenario from the command line:

```bash
npx --yes newman run postman/Kursora.postman_collection.json \
  -e postman/Kursora.local.postman_environment.json \
  --folder "Demo scenario"
```

The Postman responses also show the cache effect (with `CatalogDemo:SlowQueryMs`), the payment failure rate changing at runtime, and the `X-Instance-Id` header switching between instances.

---

## 6. Running the system

You need Docker with Compose v2. For IDE runs and tests you also need the .NET 11 SDK and Node.js.

```bash
git clone https://github.com/serkanozbeykurucu/kursora-microservices.git
cd kursora-microservices
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml up --build
```

When the gateway and the frontend are healthy, these are the main addresses:

| URL | Purpose |
|---|---|
| http://localhost:3000 | Frontend |
| http://localhost:5000 | API gateway |
| http://localhost:8500 | Consul |
| http://localhost:15672 | RabbitMQ (guest/guest) |
| http://localhost:18888 | Aspire Dashboard |
| http://localhost:8025 | Mailpit |

The seed users all have the password `Passw0rd!`: `admin@kursora.dev`, `ayse.instructor@kursora.dev` and `student1@kursora.dev`. Run the tests with `dotnet test Kursora.slnx`, and the API scenario with the Newman command in Section 5.5. `docker compose -f deploy/docker-compose.yml down -v` stops the system and deletes its data.

---

## 7. Limitations and future work

- The system only runs locally, on docker-compose. I looked at free cloud tiers (Render, an Oracle Cloud Always Free VM, Azure for Students), but none of them can run the twelve containers this system needs without sleeping instances or tight memory limits. Scaling is shown with `--scale catalog-service=2`, not with an orchestrator. Every service is already in a container, registers itself and has liveness and readiness endpoints, so moving to Kubernetes would mostly mean writing manifests. Kubernetes services and probes could then take over from Consul and the compose health checks.
- Checkout depends on Catalog. Polly limits the damage with a fast 503 when the circuit is open, but nobody can check out while Catalog is down. A price copy inside Ordering, updated by events, would remove this dependency. It is the most likely next step.
- Review eligibility, enrollment counts and rating averages update asynchronously. A review sent a few hundred milliseconds after a purchase can be rejected, and course statistics are always slightly behind.
- Identity bearer tokens cannot be revoked one by one. Logout stops refresh, and access tokens expire after 15 minutes. All services share one key ring in Redis, so rotating the key signs everybody out at once.
- Payments use a fake provider and email goes to Mailpit. There is no real payment provider or SMTP service.
- .NET 11 is a Standard Term Support release, so its support window is shorter than an LTS release. AutoMapper, FluentAssertions and MassTransit are pinned to their last open-source versions. When those versions stop getting fixes, each one will need a decision: pay for the licence or replace the library.
- The Aspire Dashboard is a development tool. The services only depend on OTLP, so a production backend can replace it without code changes.

---

## 8. Conclusion

Kursora is an online course marketplace built from five .NET microservices, a YARP gateway and a Next.js frontend. It covers service discovery, a gateway, synchronous and event-based communication, caching, central configuration, authentication, resilience, tracing, load balancing and automated tests, and it all runs with one `docker compose up`.

The main design choices are:

- Each service owns its database.
- Services mostly talk through events, which are published from a transactional outbox.
- There is one synchronous call between services, from Ordering to Catalog, and Polly protects it.
- Every service registers in Consul and reads its configuration from there.

Because of these choices, the system keeps working when one part fails. If Catalog is down, the circuit breaker answers with a fast 503. If RabbitMQ is down, events wait in the outbox. If the Notification service is stopped, messages wait in its queue.

A few lessons stood out for me while building it. Eventual consistency is a user-experience problem as much as a technical one, and it has to be planned from the start. The outbox is what makes event-driven communication reliable. Without it, a crash at the wrong moment can save an order and lose its event. And a distributed system only becomes understandable once one request can be followed as one trace across HTTP and messaging.
