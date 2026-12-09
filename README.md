# Rebtel.Assignment.MainTask — Library API System

A Clean Architecture, gRPC-backed .NET 10 Library API system providing operational lending management and analytics insights into inventory status, user activity, reading pace, and co-borrowing patterns.

## Architecture Overview

The solution separates the **API Layer** (`WebApi`) from the **Service Layer** (`Service`) over **gRPC**, while structuring the Service Layer using Clean Architecture + CQRS (`MediatR`):

```text
HTTP Client / Swagger
        │
        ▼ (HTTP / REST + JSON + ProblemDetails)
┌────────────────────────────────────────────────┐
│  Rebtel.Assignment.MainTask.WebApi (API Layer) │
└───────────────────────┬────────────────────────┘
                        │ gRPC over HTTP/2 (Protobuf Contracts)
                        ▼
┌────────────────────────────────────────────────┐
│ Rebtel.Assignment.MainTask.Service (gRPC Host) │
│   ├── Application  (MediatR CQRS, DTOs, Logic) │
│   ├── Domain       (Entities, Rules, Contracts)│
│   └── Infrastructure (EF Core, SQL Server)     │
└────────────────────────────────────────────────┘
```

### Solution Projects

| Project | Role |
|---|---|
| `Rebtel.Assignment.MainTask.Domain` | Entities (`Book`, `User`, `Loan`), domain exceptions, `Result<T>` + `Error` types, `IUnitOfWork`, repository interfaces, and read-model projections. |
| `Rebtel.Assignment.MainTask.Application` | CQRS commands/queries & MediatR handlers returning `Result<T>`, DTOs, `Errors` factory, `ReadingPaceCalculator`, and `AddApplicationServices()`. |
| `Rebtel.Assignment.MainTask.Infrastructure` | `AppDbContext`, EF Core entity configurations & migrations (`MSSQLLocalDB`), repositories, `UnitOfWork`, and idempotent `LibraryDataSeeder`. |
| `Rebtel.Assignment.MainTask.Contracts` | Shared `.proto` definitions (`books.proto`, `users.proto`, `loans.proto`, `analytics.proto`) generating gRPC server bases and client stubs. |
| `Rebtel.Assignment.MainTask.Service` | ASP.NET Core gRPC Server hosting the business logic & database operations, with `GrpcResultExtensions` (Result→gRPC unwrapping), `GrpcExceptionInterceptor`, and startup migration/seeding. |
| `Rebtel.Assignment.MainTask.WebApi` | ASP.NET Core Web API with REST controllers, Swagger UI, DataAnnotations validation, health checks, and `ExceptionHandlingMiddleware` (`RpcException` -> RFC `ProblemDetails`). |
| `tests/*.UnitTests` | Pure unit tests for domain invariants, reading pace math, MediatR handlers (mocked repos), and gRPC-to-HTTP error mapping. |
| `tests/*.IntegrationTests` | Real SQL Server integration tests for migrations, unique constraints, `RowVersion` optimistic concurrency, stable paging, and analytics SQL queries. |
| `tests/*.FunctionalTests` | Isolated feature tests for `WebApi` (mocked gRPC clients) and `Service` (in-memory `TestServer` gRPC calls against an isolated SQL Server database). |
| `tests/*.SystemTests` | Full end-to-end flows hitting `WebApi` via HTTP -> real gRPC serialization -> `Service` -> real SQL Server. |

---

## Key Design Decisions & Assumptions

1. **Reading Pace Estimation (`pages/day`)**:
   - Calculated exclusively from completed (returned) loans (`ReturnedAtUtc != null`), because active loans do not yet have a return duration.
   - To avoid division-by-zero or distorted extrapolation when a book is borrowed and returned on the same day (< 24 hours), the minimum reading duration per loan is clamped to **1.0 day** (`Math.Max(1.0, (ReturnedAtUtc - BorrowedAtUtc).TotalDays)`).
   - Both per-book breakdown and overall weighted average (`TotalPagesRead / TotalReadingDays`) are returned.
2. **Inventory & Concurrency Protection**:
   - Each `Book` stores `TotalCopies`, `AvailableCopies`, and a SQL Server `rowversion` concurrency token (`RowVersion`), plus database `CHECK` constraints (`0 <= AvailableCopies <= TotalCopies`).
   - A borrower cannot hold two simultaneous active loans for the same book. This is enforced by a filtered unique index (`UserId, BookId WHERE ReturnedAtUtc IS NULL`), not only by an application check, so concurrent requests cannot bypass it.
   - Borrowing retries up to 3 times when another request updated the same book first (rowversion conflict), so contention alone does not produce a 409; a 409 means the copies really ran out or contention persisted.
   - `Loan` also carries a `rowversion`, so two concurrent returns of the same loan cannot both succeed.
3. **Database & Seeding**:
   - Uses `MSSQLLocalDB` (`Server=(localdb)\mssqllocaldb;Database=RebtelLibraryDb`).
   - On startup of `Service`, `Database.MigrateAsync()` and `LibraryDataSeeder.SeedAsync()` run automatically (configurable via `Database:AutoMigrate` and `Database:SeedSampleData` in `appsettings.json`), prepopulating 6 books, 5 users, and 15 historical/active loans.
   - **Note on horizontal scaling**: migrations and seeding run on every replica at startup. Running more than one `Service` replica without first disabling `Database:AutoMigrate` causes migration race conditions. For multi-replica production deployments, run migrations via an init container, migration bundle (`dotnet ef migrations bundle`), or CI/CD pipeline before scaling.
4. **Security**:
   - Authentication/authorization are intentionally omitted as specified in the assignment constraints.
5. **Error Handling — Result Pattern + gRPC Exception Boundary**:
   
   The error-handling pipeline follows a **three-layer strategy**:
   
   **Layer 1 — Application (`Result<T>`)**:
   MediatR handlers return `Result<T>` (success or failure) instead of throwing exceptions for expected business outcomes. The `Errors` factory (`Errors.NotFound()`, `Errors.Conflict()`, `Errors.Validation()`) produces structured `Error` objects with a `Code`, `Message`, and `ErrorType`.
   
   **Layer 2 — gRPC Boundary (`ThrowOnFailure`)**:
   gRPC service methods unwrap results via `GrpcResultExtensions.ThrowOnFailure()`, which maps `ErrorType` → gRPC `StatusCode` and throws an `RpcException` for failures. This keeps proto contracts free of error payloads.
   
   **Layer 3 — Domain Invariants (Safety Net)**:
   Entities and value objects protect their invariants by throwing `DomainException` subclasses (invalid constructors, exhausted copies, duplicate returns). Handlers call them through `DomainResult.Try(...)`, and persistence conflicts (unique-key violations, rowversion conflicts) are caught by `TrySaveChangesAsync`, so handlers return every expected failure as a `Result`. `GrpcExceptionInterceptor` remains only as a safety net for anything that still escapes.

   **One mapping, no drift**: each `DomainException` declares its `ErrorType`; `Errors.From(exception)` is the only exception → `Error` translation, and `GrpcResultExtensions.ToStatusCode()` is the only `ErrorType` → gRPC status table. Both the `Result` path and the interceptor use them.
   
   | ErrorType | gRPC StatusCode | HTTP Status | Source |
   |---|---|---|---|
   | `NotFound` | `NotFound` | 404 | Handler: entity not in repository |
   | `Validation` | `InvalidArgument` | 400 | Handler: invalid pagination/dates |
   | `Conflict` | `FailedPrecondition` | 409 | Handler: duplicate ISBN, duplicate loan |
   | *Domain exception* | via its `ErrorType` (same table) | 400 / 404 / 409 | Entity: invariant violation |
   | *Unhandled* | `Internal` | 500 | Interceptor catch-all |
   
   The `ExceptionHandlingMiddleware` (WebApi) converts `RpcException` → RFC 7807 `ProblemDetails` via `MapStatusCode()`, and the gRPC `Status.Detail` message is passed through as the user-facing detail for 4xx responses. For 5xx responses the detail is logged but replaced with a generic message, so transport or internal exception text never reaches API clients.
6. **Pagination**:
   - All list endpoints take `limit` (1–100) and `offset` (≥ 0). An omitted gRPC `limit` arrives as proto3's default `0` and means "use the endpoint default" (20 for lists, 10 for analytics), never an empty page.
   - Every paged response returns the `limit` and `offset` the service actually applied.
   - Every ordering ends with the primary key as a tiebreaker, so `OFFSET`/`FETCH` paging never repeats or skips rows when sort keys tie (e.g. two users with the same name).
   - Date windows are half-open: `from <= BorrowedAtUtc < to`.
7. **Two Kestrel endpoints on the Service**:
   - gRPC requires HTTP/2. Without TLS, Kestrel cannot negotiate HTTP/2 on an endpoint that also accepts HTTP/1.1 (an `Http1AndHttp2` endpoint downgrades cleartext connections to HTTP/1.1, and gRPC clients fail with `HTTP_1_1_REQUIRED`).
   - The Service therefore listens on an **HTTP/2-only gRPC endpoint** (`5104`, container `8080`) and a separate **HTTP/1.1 management endpoint** (`5105`, container `8081`) for health checks and Prometheus metrics. Both are configured under `Kestrel:Endpoints` in `appsettings.json`.
8. **Contract-First gRPC (`.proto` over Code-First)**:
   - `.proto` files are language-neutral, single-source-of-truth contracts, and give explicit control over field numbering and wire format. They're also directly consumable by `buf`, `grpcurl`, and Postman for debugging and breaking-change detection.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/) (`10.0.100` or later)
- SQL Server: LocalDB (`MSSQLLocalDB`, Windows) for local runs, **or** Docker (see *Running with Docker Compose*)

---

## Running the Application

Because the API Layer communicates with the Service Layer over gRPC, start **both** hosts (in two terminals, or via Visual Studio multiple startup projects):

### Terminal 1 — Start the gRPC Service Layer
```powershell
dotnet run --project Rebtel.Assignment.MainTask.Service
```
- gRPC: `http://localhost:5104` (HTTP/2 only)
- Management (HTTP/1.1): `http://localhost:5105`
- Automatically creates/migrates `RebtelLibraryDb` on `(localdb)\mssqllocaldb` and seeds sample data (override `ConnectionStrings:DefaultConnection` to use another SQL Server).
- Health check: `http://localhost:5105/health`
- Liveness: `http://localhost:5105/health/live`
- Readiness: `http://localhost:5105/health/ready` (includes DB connectivity)
- Metrics (Prometheus): `http://localhost:5105/metrics`

### Terminal 2 — Start the HTTP Web API Layer
```powershell
dotnet run --project Rebtel.Assignment.MainTask.WebApi
```
- Listens on `http://localhost:5026` (and `https://localhost:7093`)
- Swagger UI: `http://localhost:5026/swagger`
- Health check: `http://localhost:5026/health`
- Liveness: `http://localhost:5026/health/live`
- Readiness: `http://localhost:5026/health/ready` (includes gRPC service connectivity)
- Metrics (Prometheus): `http://localhost:5026/metrics`
- Ready-to-run sample requests are also available in `Rebtel.Assignment.MainTask.WebApi/Rebtel.Assignment.MainTask.WebApi.http`.

### Running with Docker Compose
```bash
cp .env.example .env        # then set a strong SQL_SA_PASSWORD
docker compose up -d --build
```
- WebApi: `http://localhost:5026` (Swagger at `/swagger` in the Development override)
- Service: gRPC `localhost:5104`, health/metrics `http://localhost:5105`
- `SQL_SA_PASSWORD` is required; compose refuses to start without it, and no password is baked into the images.
- Behind a reverse proxy, list the proxy IPs in `ForwardedHeaders__KnownProxies__0`, `__1`, … so the per-IP rate limiter (100 requests/minute) sees real client addresses.

---

## Key HTTP API Endpoints

### Operational Management
- `GET /api/books` | `GET /api/books/{id}` | `POST /api/books`
- `GET /api/users` | `GET /api/users/{id}` | `POST /api/users`
- `GET /api/loans?userId=...&bookId=...&activeOnly=...` | `GET /api/loans/{id}`
- `POST /api/loans` (borrow a book)
- `POST /api/loans/{id}/return` (return a borrowed book)

### Business Analytics Insights
1. **Most Borrowed Books:**
   `GET /api/analytics/books/most-borrowed?limit=10&from=...&to=...`
2. **Top Borrowers in Time Frame:**
   `GET /api/analytics/users/top-borrowers?from=2026-01-01T00:00:00Z&to=2026-12-31T23:59:59Z&limit=10`
3. **User Reading Pace (Pages/Day):**
   `GET /api/analytics/users/{userId}/reading-pace?bookId=...`
4. **Also Borrowed Books (Co-borrowing Patterns):**
   `GET /api/analytics/books/{bookId}/also-borrowed?limit=10`

---

## Health Checks & Metrics

Both hosts expose health check and Prometheus metrics endpoints:

| Endpoint | Service (5105) | WebApi (5026) | Purpose |
|---|---|---|---|
| `/health` | ✅ | ✅ | Aggregated health (K8s-style JSON) |
| `/health/live` | ✅ | ✅ | Liveness — process alive |
| `/health/ready` | ✅ | ✅ | Readiness — DB + gRPC connectivity |
| `/metrics` | ✅ | ✅ | Prometheus scrape target |

### Health check probes

| Check | Project | Tag | Details |
|---|---|---|---|
| `self` | Service + WebApi | `live` | Always Healthy while the process is running |
| `database` | Service | `ready` | Verifies SQL Server connectivity |
| `grpc-service` | WebApi | `ready` | Calls the Service's `/health/ready` on its management endpoint (`ServiceGrpc:HealthAddress`) |

- Kubernetes: set `livenessProbe` → `/health/live`, `readinessProbe` → `/health/ready`.
- Docker Compose: container healthchecks use `/health/live` for both services (the Service's on management port `8081`).

### Metrics exported to Prometheus

All metrics are served at `/metrics` in Prometheus exposition format via OpenTelemetry:

| Source | Metric prefix | Description |
|---|---|---|
| ASP.NET Core | `http_server_*` | Request duration, count, active requests |
| HTTP Client | `http_client_*` | Outgoing HTTP call duration and count |
| .NET Runtime | `process_*`, `dotnet_*` | GC, CPU, memory, thread pool |
### Sample Prometheus queries

```promql
# Request rate per second
rate(http_server_request_duration_seconds_count[1m])

# 99th percentile latency
histogram_quantile(0.99, rate(http_server_request_duration_seconds_bucket[5m]))
```

---

## Running Automated Tests

All tests use **xUnit**. Unit tests and the WebApi functional tests need no database. Integration, Service functional, and System tests create and drop an isolated temporary database per test class, on the first SQL Server available:

1. the server in the `TEST_SQLSERVER_CONNECTION` environment variable (e.g. a CI service container), else
2. LocalDB (`(localdb)\mssqllocaldb`) on Windows, else
3. a throwaway SQL Server container started automatically via **Testcontainers** (requires Docker; this is the default on macOS/Linux).

### Run the entire test suite
```powershell
dotnet test Rebtel.Assignment.MainTask.slnx
```

### Run individual test layers
```powershell
dotnet test tests/Rebtel.Assignment.MainTask.UnitTests
dotnet test tests/Rebtel.Assignment.MainTask.IntegrationTests
dotnet test tests/Rebtel.Assignment.MainTask.FunctionalTests
dotnet test tests/Rebtel.Assignment.MainTask.SystemTests
```
