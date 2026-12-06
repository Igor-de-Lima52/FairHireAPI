# Testing

The test project is `FairHire.Tests` (xUnit 2.5.3, `Microsoft.NET.Test.Sdk` 17.8.0, EF Core InMemory 8.0.34, `Microsoft.AspNetCore.Mvc.Testing` 8.0.34, coverlet collector 6.0.0).

## Commands

```powershell
dotnet test FairHire.sln -c Release --nologo
```

Run a subset:

```powershell
dotnet test FairHire.sln -c Release --nologo --filter "FullyQualifiedName~FairHire.Tests.Domain"
dotnet test FairHire.sln -c Release --nologo --filter "FullyQualifiedName~ApiAuthenticationTests"
dotnet test FairHire.sln -c Release --nologo --filter "DisplayName~BlindProfile"
```

Collect coverage:

```powershell
dotnet test FairHire.sln -c Release --nologo `
  --collect:"XPlat Code Coverage" `
  --results-directory TestResults
```

The collector writes a Cobertura XML file under `TestResults/<guid>/coverage.cobertura.xml`. Generate HTML with a locally installed ReportGenerator if desired; it is not a project dependency.

Use Release. Debug test execution is blocked by Smart App Control on some Windows workstations with `0x800711C7`. The Debug build still compiles.

## Test inventory

As of the last recorded verification run:

| Metric | Count |
| --- | --- |
| `[Fact]` | 193 |
| `[Theory]` | 15 |
| `[InlineData]` | 93 |
| Executable cases | 286 |

All theories use `[InlineData]`, so executable cases equal facts plus inline rows.

| Area | Files | Facts | Theory declarations | Inline rows | Cases |
| --- | --- | --- | --- | --- | --- |
| API middleware | `API/MiddlewareTests.cs` | 6 | 3 | 11 | 17 |
| Anonymization | `Application/Anonymization/*` | 5 | 0 | 0 | 5 |
| Mapping | `Application/Mapping/*` | 3 | 0 | 0 | 3 |
| Application services | `Application/Services/*` | 60 | 1 | 2 | 62 |
| Validators | `Application/Validators/*` | 25 | 3 | 10 | 35 |
| Architecture | `Architecture/ArchitectureTests.cs` | 7 | 0 | 0 | 7 |
| Controllers | `Controllers/*` | 29 | 0 | 0 | 29 |
| Domain | `Domain/*` | 31 | 2 | 5 | 36 |
| Infrastructure | `Infrastructure/*` | 14 | 6 | 65 | 79 |
| Integration | `Integration/*` | 13 | 0 | 0 | 13 |
| **Total** |  | **193** | **15** | **93** | **286** |

## What is covered

### Domain

- Application stage transition rules: allowed forward transitions, rejection, hiring, and terminal states.
- Application invariants and status/stage consistency.
- Blind profile creation and detail rules, including anonymous code and absence of PII.
- Candidate evaluation score validation.
- Diversity survey consent rules.
- Job selection criterion weight and activation rules.
- Pagination defaults and clamping.

Domain tests are pure and have no I/O.

### Application services

Each service is tested with fakes for repositories and account stores:

- `AuthenticationServiceTests` — login success/failure, inactive/locked behavior, refresh rotation and reuse, logout, change-password revocation and audit.
- `BlindScreeningServiceTests` — idempotent blind profile creation, PII sanitization, missing application/profile, unique code generation, evaluation submission, audit entries.
- `SelectionPipelineServiceTests` — listing, stage advancement, invalid transitions, event history, metrics.
- `FairnessAuditServiceTests` — criterion create/update, duplicate names, weight totals, audit execution and persistence, audit log queries.
- `DiversityAnalyticsServiceTests` — consent-only aggregation, metric grouping, funnel report, comparison, validation.
- `UserManagementServiceTests` — create/list/update users, role replacement, self-deactivation guard, last-admin guard, password reset, audit.

Fakes live in `Helpers/FakeRepositories.cs` and `Helpers/FakeIdentityStores.cs`. Controller tests use `Controllers/FakeApplicationServices.cs`.

### Validators

`ApplicationValidatorTests` and `IdentityValidatorTests` cover FluentValidation rules for login, refresh, logout, change-password, user create/update/roles/status/reset, blind profile creation, evaluation submission, stage advancement, criteria, fairness audit, audit log queries, and diversity requests. They assert both accepted and rejected shapes, including the password policy.

### Controllers

Controller tests instantiate controllers with fake services and assert:

- Status codes and action results.
- Route and query binding.
- Response shapes and pagination.
- Authorization attributes are present as expected.
- Correct principal-derived user and actor ids.

`FakeApplicationServices.cs` contains in-memory implementations used only by these tests.

### API middleware

`MiddlewareTests` exercises `GlobalExceptionMiddleware` and `SecurityHeadersMiddleware` directly with `DefaultHttpContext`:

- Exception-to-status mapping for validation, domain, not-found, conflict, forbidden, and unknown errors.
- Production masking of `500` details versus Development detail passthrough.
- Problem-details shape, `traceId`, `timestamp`, and `errors`.
- Response-started behavior.
- Security headers, auth-path cache headers, and header preservation.

### Infrastructure

- `FairHireDbContextModelTests` asserts table names, schemas, computed columns, unique indexes and filters, decimal precision, check constraints, delete behavior, and key mappings. It builds the EF model only; it does not require a database.
- `MigrationTests` asserts that both migrations are discovered and that the model snapshot contains Identity and refresh-token entities. It configures SQL Server but does not connect.
- `RefreshTokenStoreTests` uses the EF InMemory provider to verify hashing, creation, rotation, reuse revocation, logout revocation, expiry, and lifetime validation.

### Architecture

`ArchitectureTests` enforces dependency direction and privacy boundaries:

- Domain references no other FairHire project.
- Application references Domain but not Infrastructure or API.
- Infrastructure references Application and Domain but not API.
- API composes Application and Infrastructure.
- Controllers do not hold persistence types.
- Controller actions do not return sensitive domain entities.
- `BlindProfileDto` exposes no direct candidate identity properties.

### Integration

`ApiAuthenticationTests` and `ApiAccountSecurityTests` boot the real API through `WebApplicationFactory<Program>`:

- HTTPS base address with automatic redirects disabled.
- Development environment, InMemory database named per factory instance, `EnsureCreated`, seeded roles plus an Auditor and an Admin.
- JWT settings injected through environment variables and in-memory configuration.
- Real routing, authentication, authorization, model binding, middleware, and serialization.

Covered flows:

- `401` without a token and security/cache headers on auth routes.
- Login returns access and refresh tokens; `/api/auth/me` returns the user.
- Generic `401` for invalid credentials.
- Policy enforcement: wrong role gets `403`, Admin gets `200`.
- Refresh rotation and reuse detection.
- Logout.
- Change password.
- User deactivation and last-admin protection.
- Account lockout after repeated failures.

## Test doubles and data

- Integration tests never touch LocalDB or SQL Server. They replace `DbContextOptions<FairHireDbContext>` with a unique InMemory database.
- Each `ApiWebApplicationFactory` uses a fresh database name, so tests are isolated.
- Integration secrets are fixed test values. They are not production secrets.
- Service tests use hand-written fakes rather than a mocking framework.
- Tests do not depend on test ordering; xUnit parallelizes by collection.

## Coverage

The last recorded Release run produced approximately **50.4% line** and **50.0% branch** coverage. There is no coverage threshold in the build, so a lower number does not fail CI.

The uncovered portion is concentrated in:

- EF Core configurations and migrations that are exercised indirectly.
- Repository implementations and `UnitOfWork`.
- SQL-dependent query paths.
- Some controller branches and error paths.
- Startup and dependency-injection wiring.

If coverage becomes a gate, add an end-to-end suite against a disposable SQL Server database and a coverage threshold in CI. Do not raise coverage with assertion-free tests.

## Known gaps

- No test applies migrations to a real SQL Server instance. Schema correctness is asserted at the model level and by migration discovery.
- Integration tests use the InMemory provider, which does not enforce relational constraints, check constraints, indexes, computed columns, or SQL Server-specific behavior.
- No load, soak, or performance tests.
- No automated accessibility or UI tests because the repository ships only an API.
- Rate limiter behavior is configured but not covered by an integration test that drives a partition over its limit.
- Refresh-token expiry is tested at the store level, not by waiting in an integration test.
- No mutation testing or property-based testing.

## Adding tests

1. Put domain rules in `Domain/`, service behavior in `Application/Services/`, validator rules in `Application/Validators/`, HTTP contracts in `Controllers/`, and full-pipeline behavior in `Integration/`.
2. Prefer a `[Theory]` with `[InlineData]` for table-driven cases.
3. Use the existing fakes before introducing a new test library.
4. For a new endpoint, add a controller test for binding and status mapping and an integration test for authentication and policy behavior.
5. Run `dotnet test FairHire.sln -c Release --nologo` before finishing.
