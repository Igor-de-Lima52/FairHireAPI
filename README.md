# FairHire API

FairHire is a recruitment API built around blind screening and fairness in hiring. It separates identifiable candidate data from the profile recruiters evaluate, enforces a stage-based selection pipeline, audits weighted selection criteria, and aggregates voluntary demographic data with consent and small-group suppression.

This repository is the backend only: ASP.NET Core 8, EF Core 8, SQL Server, ASP.NET Core Identity, and JWT bearer authentication.

## Documentation

| Document | Contents |
| --- | --- |
| [docs/API.md](docs/API.md) | Full endpoint reference, payloads, status codes, enums, policies. |
| [docs/FairHire.postman_collection.json](docs/FairHire.postman_collection.json) | Postman collection covering every endpoint (import into Postman). |
| [docs/DATABASE.md](docs/DATABASE.md) | Schemas, tables, keys, indexes, constraints, migrations, seeding. |
| [docs/SETUP.md](docs/SETUP.md) | Prerequisites, configuration, database setup, run, troubleshooting. |
| [docs/SECURITY.md](docs/SECURITY.md) | Authentication, authorization, rate limits, headers, privacy, limitations. |
| [docs/TESTING.md](docs/TESTING.md) | Test commands, inventory, coverage, known gaps. |
| [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md) | Requirement catalog and traceability to endpoints and tests. |
| [docs/DEMO.md](docs/DEMO.md) | End-to-end demo with SQL bootstrap and PowerShell calls. |

## Capabilities

- Blind profiles with unique anonymous codes, no direct candidate identity, and PII redaction in free-text fields.
- Competency evaluations scored 0–10 with a computed overall score.
- Stage pipeline with explicit allowed transitions, rejection reasons, append-only history, and conversion metrics.
- Weighted selection criteria and a heuristic fairness audit.
- Consent-only diversity analytics by gender, race/ethnicity, and disability status, with a minimum group size of 5.
- Admin user management with self-protection and last-active-Admin safeguards.
- HS256 JWT access tokens, rotating hashed refresh tokens, reuse detection, lockout, and rate limiting.
- Paginated audit log querying restricted to Auditor and Admin.

## Architecture

| Project | Responsibility |
| --- | --- |
| `FairHire.Domain` | Entities, enums, rules, domain exceptions. |
| `FairHire.Application` | Services, DTOs, validators, mappings, repository contracts. |
| `FairHire.Infrastructure` | EF Core, SQL Server, Identity, repositories, migrations, seeding. |
| `FairHire.API` | Controllers, request/response models, middleware, auth, Swagger. |
| `FairHire.Tests` | Domain, service, validator, controller, middleware, persistence, architecture, and HTTP integration tests. |

Dependencies point inward: Domain has none; Application depends on Domain; Infrastructure depends on Application and Domain; API composes Application and Infrastructure. `ArchitectureTests` enforces this and checks that controllers do not expose sensitive domain entities.

### Note on MVVM and RESTful APIs

This project was implemented as a backend-only RESTful API using ASP.NET Core 8. The assignment did not require a front-end or client application, so MVVM was not applied to this solution.

MVVM (Model-View-ViewModel) is a presentation pattern designed for user-interface applications (for example, WPF, MAUI, or web/mobile clients), where a View binds to a ViewModel. A RESTful API does not have a View layer or UI data binding. Instead, it exposes resources through HTTP endpoints and organizes responsibilities through controllers, request/response contracts (DTOs), services, and domain rules.

For this backend scope, the project uses the layered architecture commonly adopted for ASP.NET Core 8 RESTful APIs (`API`, `Application`, `Domain`, and `Infrastructure`), which separates presentation, business logic, and infrastructure concerns appropriately. MVVM would make sense in a separate client consuming this API, but it is not applicable to the backend itself.

## Security model

Roles: `Recruiter`, `HRManager`, `Auditor`, `Admin`.

| Policy | Recruiter | HRManager | Auditor | Admin |
| --- | --- | --- | --- | --- |
| Blind screening read/evaluate | Yes | Yes | No | Yes |
| Selection pipeline writes | Yes | Yes | No | Yes |
| Pipeline metrics | Yes | Yes | Yes | Yes |
| Diversity analytics | No | Yes | Yes | Yes |
| Criteria writes and fairness audit writes | No | Yes | No | Yes |
| Fairness and audit-log reads | No | Yes | Yes | Yes |
| User management | No | No | No | Yes |

- Access tokens last 15 minutes and carry only `sub`, `jti`, and `role`.
- Refresh tokens are 512-bit opaque values; only SHA-256 hashes are stored. They rotate on use, expire after 7 days, and reuse revokes the user's active refresh tokens.
- Passwords require 12+ characters with upper, lower, digit, non-alphanumeric, and 4 unique characters. Five failures lock the account for 15 minutes.
- Login is limited to 5 requests per 10 minutes per IP; refresh/logout to 30 per minute per IP; global limit is 200 per minute.
- Security headers, no-store caching on auth/user responses, explicit CORS origins, HTTPS redirection, and HSTS outside Development are enabled.

See [docs/SECURITY.md](docs/SECURITY.md) for details and limitations.

## API overview

All routes except login, refresh, and logout require a bearer token.

| Method | Route | Policy |
| --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous, rate limited |
| `POST` | `/api/auth/refresh` | Anonymous, rate limited |
| `POST` | `/api/auth/logout` | Anonymous, rate limited |
| `POST` | `/api/auth/change-password` | Authenticated |
| `GET` | `/api/auth/me` | Authenticated |
| `GET`/`POST` | `/api/users` | `UserManagement` |
| `GET`/`PUT` | `/api/users/{id}` | `UserManagement` |
| `PUT` | `/api/users/{id}/roles` | `UserManagement` |
| `PATCH` | `/api/users/{id}/status` | `UserManagement` |
| `POST` | `/api/users/{id}/reset-password` | `UserManagement` |
| `GET`/`POST` | `/api/blind-profiles` | `BlindScreeningRead` / `BlindScreeningEvaluate` |
| `GET` | `/api/blind-profiles/{applicationId}` | `BlindScreeningRead` |
| `POST` | `/api/blind-profiles/{applicationId}/evaluations` | `BlindScreeningEvaluate` |
| `POST` | `/api/applications/{applicationId}/stage` | `SelectionPipeline` |
| `GET` | `/api/applications/{applicationId}/history` | `SelectionPipeline` |
| `GET` | `/api/pipeline` | `PipelineMetrics` |
| `GET` | `/api/pipeline/metrics` | `PipelineMetrics` |
| `GET` | `/api/jobs/{jobId}/diversity/funnel` | `DiversityAnalytics` |
| `GET` | `/api/jobs/{jobId}/diversity/comparison` | `DiversityAnalytics` |
| `GET` | `/api/diversity/report?jobId=...` | `DiversityAnalytics` |
| `POST`/`GET` | `/api/jobs/{jobId}/criteria` | `FairnessAuditWrite` / `FairnessAuditRead` |
| `PUT` | `/api/jobs/{jobId}/criteria/{criterionId}` | `FairnessAuditWrite` |
| `POST` | `/api/jobs/{jobId}/fairness-audit` | `FairnessAuditRead` |
| `GET` | `/api/jobs/{jobId}/disparities` | `FairnessAuditRead` |
| `GET` | `/api/audit-logs` | `AuditLogsRead` |

There is no criterion `DELETE`, no job/candidate/application creation endpoint, and no diversity survey submission endpoint. `GET /api/diversity/report` requires the `jobId` query parameter. See [docs/API.md](docs/API.md) for request and response bodies.

## Quick start

Requirements: .NET SDK 8 (`global.json` pins `8.0.428`), SQL Server or LocalDB, and PowerShell.

```powershell
dotnet tool restore
dotnet restore FairHire.sln

dotnet user-secrets set "Jwt:SecretKey" "<at-least-32-bytes-of-random-text>" --project FairHire.API

dotnet ef database update `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure

dotnet run --project FairHire.API --launch-profile https
```

- API: `https://localhost:7078`
- Swagger UI (Development only): `https://localhost:7078/swagger`
- Health: `/health`

Development seeding is opt-in. Set `Database:SeedOnStartup=true` to apply migrations, insert two sample jobs and six weighted criteria, create seven demo candidates, candidate profiles, and applications, create roles, and optionally create a development Admin from `Identity:DevelopmentAdmin:*`. The seeding is idempotent and backfills missing rows on later runs.

The repository includes `Dockerfile` and `docker-compose.yml` for a full local stack (API + SQL Server). The first `docker compose up --build` starts SQL Server, applies migrations, creates the admin, jobs, candidates, and applications automatically. See [Docker](#docker).

Full setup, secrets, seeding, migration, and troubleshooting steps: [docs/SETUP.md](docs/SETUP.md). A runnable demo with sample data: [docs/DEMO.md](docs/DEMO.md).

## Docker

```powershell
Copy-Item .env.example .env
docker compose up --build
```

- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Health: `http://localhost:8080/health`
- SQL Server: `localhost:1434` (host port configurable with `MSSQL_HOST_PORT`; avoids clashing with a local instance on 1433)
- Default admin: `admin@fairhire.test` / `FairHire!Admin2026` (override through `.env`).
- On first start the container seeds 2 jobs, 6 criteria, 7 candidates, 7 candidate profiles, 7 applications, roles, and the admin.
- Reset all data with `docker compose down -v`.

## Tests

```powershell
dotnet build FairHire.sln -c Release --nologo
dotnet test FairHire.sln -c Release --nologo
```

The suite contains 193 facts, 15 theory declarations, 93 inline rows, and 286 executable cases. Last recorded Release coverage was approximately 50.4% line and 50.0% branch. No coverage threshold is enforced.

Use Release on Windows workstations where Smart App Control blocks the Debug test assembly with `0x800711C7`. Integration tests use the EF InMemory provider and do not require SQL Server; relational constraints and migrations are not exercised against a real database. Details: [docs/TESTING.md](docs/TESTING.md).

## Project status

The repository includes this documentation set, endpoint/model XML documentation, and Swagger metadata. The API, database, security, and tests described here are implemented; the coverage and testing limitations above are real.

Known gaps:

- No HTTP endpoints to create or list jobs, candidates, profiles, or applications.
- No diversity survey submission endpoint; analytics can only use data inserted directly or by a future feature.
- Fairness findings are heuristic and are not persisted as audit snapshots or computed as statistical adverse-impact analysis.
- No MFA, email confirmation, password recovery, API versioning, or immediate access-token revocation.
- No CI pipeline definition, load tests, or automated security scanning in the repository.

The requirement-by-requirement status is in [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

## Technology

- .NET 8, ASP.NET Core 8, C#
- Entity Framework Core 8 and SQL Server
- ASP.NET Core Identity with EF Core stores
- JWT bearer authentication and role-based policies
- FluentValidation
- Swashbuckle / OpenAPI
- xUnit, EF Core InMemory, `WebApplicationFactory`, coverlet
- Microsoft dependency injection, async LINQ, DTOs

## Repository layout

```text
FairHire.API/             controllers, request/response models, middleware, auth, Swagger
FairHire.Application/     services, DTOs, validators, mappings, contracts
FairHire.Domain/          entities, enums, rules, exceptions
FairHire.Infrastructure/  EF Core, Identity, repositories, migrations, seeders
FairHire.Tests/           unit, persistence, architecture, and integration tests
docs/                     API, database, setup, security, testing, requirements, demo
```
