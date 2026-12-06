# Setup and Local Development

## Prerequisites

| Requirement | Notes |
| --- | --- |
| .NET SDK 8 | `global.json` pins `8.0.428` with `rollForward: latestFeature`. A compatible 8.0 feature band works. |
| SQL Server | LocalDB, a full SQL Server instance, or a reachable SQL Server container. |
| PowerShell 5.1+ | Examples use PowerShell syntax. |
| `dotnet-ef` | Restored from `.config/dotnet-tools.json` (version 8.0.34). |

Verify the SDK:

```powershell
dotnet --version
dotnet --list-sdks
```

## Restore and build

From the repository root:

```powershell
dotnet tool restore
dotnet restore FairHire.sln
dotnet build FairHire.sln -c Release
```

The Release build is used for verification because Smart App Control on some Windows workstations blocks loading the Debug test assembly. See [Troubleshooting](#troubleshooting).

## Configuration

`FairHire.API/appsettings.json` supplies non-secret defaults:

| Key | Default | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | LocalDB `FairHireDb` | Placeholder, no credential. Override per environment. |
| `Jwt:Issuer` | `FairHire` | Must match issued tokens. |
| `Jwt:Audience` | `FairHire.Client` | Must match issued tokens. |
| `Jwt:SecretKey` | empty | Required at startup; at least 32 UTF-8 bytes. |
| `Jwt:ExpirationMinutes` | `15` | Must be greater than zero. |
| `Authentication:RefreshTokenLifetimeDays` | `7` | Must be 1–90. |
| `Cors:AllowedOrigins` | `[]` | Explicit allow-list; no wildcard support. |
| `Database:SeedOnStartup` | `false` (Development file) | Enables migration + development seeding. |
| `Identity:DevelopmentAdmin:Email` | unset | Optional development Admin. |
| `Identity:DevelopmentAdmin:Password` | unset | Required when the Admin email is set. |
| `Identity:DevelopmentAdmin:DisplayName` | unset | Required when the Admin email is set. |

`appsettings.Development.json` repeats the empty `Jwt:SecretKey` and sets `Database:SeedOnStartup` to `false`.

### Secrets

Never commit a JWT key or real database credential. Use user secrets for local development:

```powershell
dotnet user-secrets set "Jwt:SecretKey" "<at-least-32-bytes-of-random-text>" --project FairHire.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection-string>" --project FairHire.API
```

Or use environment variables (double underscore separates sections):

```powershell
$env:Jwt__SecretKey = "<at-least-32-bytes-of-random-text>"
$env:ConnectionStrings__DefaultConnection = "<connection-string>"
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

Optional overrides:

```powershell
$env:Jwt__Issuer = "FairHire"
$env:Jwt__Audience = "FairHire.Client"
$env:Jwt__ExpirationMinutes = "15"
$env:Authentication__RefreshTokenLifetimeDays = "7"
$env:Cors__AllowedOrigins__0 = "https://localhost:3000"
```

The API fails fast at startup if `Jwt:SecretKey` is missing or shorter than 32 bytes.

## Database setup

### Option A: LocalDB

The default connection string uses `(localdb)\MSSQLLocalDB`. Confirm LocalDB is installed:

```powershell
sqllocaldb info
sqllocaldb start MSSQLLocalDB
```

### Option B: SQL Server or container

Set `ConnectionStrings:DefaultConnection` through user secrets or environment variables. Example:

```text
Server=localhost,1433;Database=FairHireDb;User Id=sa;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=true
```

The application applies migrations only when `Database:SeedOnStartup=true` in Development. Otherwise apply them explicitly:

```powershell
dotnet ef database update `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure
```

Use `--startup-project FairHire.Infrastructure` because the infrastructure project contains a design-time factory. This avoids host-loading issues on restricted workstations.

### Seed development data

Enable seeding for one run:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Database__SeedOnStartup = "true"
dotnet run --project FairHire.API
```

The seeder is idempotent: it looks up jobs by title, criteria by job and name, candidates by e-mail, candidate profiles by candidate, and applications by candidate and job before inserting. It always ensures the four roles exist. On a fresh database it inserts two jobs, six criteria, seven demo candidates, seven candidate profiles, and seven applications (one per pipeline stage).

Create a development Admin (all three values required):

```powershell
dotnet user-secrets set "Identity:DevelopmentAdmin:Email" "admin@example.test" --project FairHire.API
dotnet user-secrets set "Identity:DevelopmentAdmin:Password" "<strong-initial-password>" --project FairHire.API
dotnet user-secrets set "Identity:DevelopmentAdmin:DisplayName" "Development Administrator" --project FairHire.API
```

The password must satisfy the Identity policy: at least 12 characters with upper, lower, digit, non-alphanumeric, and four unique characters. Do not enable development seeding in production.

The seeder creates jobs, criteria, candidates, candidate profiles, and applications, but not blind profiles, evaluations, or diversity surveys. Use the SQL bootstrap in [DEMO.md](DEMO.md) if you need the optional diversity surveys for reporting demonstrations.

### Docker

The repository ships a multi-stage `Dockerfile` and a `docker-compose.yml` with SQL Server 2022. Copy the example environment file and start the stack:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

The compose file sets `ASPNETCORE_ENVIRONMENT=Development` and `Database__SeedOnStartup=true`. On first start the API waits for the database healthcheck, applies migrations, creates the roles and admin, and seeds jobs, criteria, candidates, and applications. Data is stored in the `fairhire-sql-data` volume.

| Item | Default |
| --- | --- |
| API | `http://localhost:8080` |
| Swagger UI | `http://localhost:8080/swagger` |
| SQL Server | `localhost:1434` (`MSSQL_HOST_PORT`) |
| Admin e-mail | `admin@fairhire.test` |
| Admin password | `FairHire!Admin2026` |

Change these values in `.env` before starting. Remove the volume with `docker compose down -v` to recreate the database from scratch.

## Run the API

Development profile (HTTPS on `https://localhost:7078`, HTTP on `http://localhost:5018`):

```powershell
dotnet run --project FairHire.API --launch-profile https
```

Other profiles from `Properties/launchSettings.json`:

| Profile | URLs |
| --- | --- |
| `http` | `http://localhost:5018` |
| `https` | `https://localhost:7078` and `http://localhost:5018` |
| `IIS Express` | `http://localhost:44206`, SSL `44362` |

In Development:

- Swagger UI: `/swagger`
- OpenAPI JSON: `/swagger/v1/swagger.json`
- Health check: `/health`

Swagger is not enabled outside Development. HSTS is enabled outside Development.

## First request

```powershell
$login = Invoke-RestMethod `
  -Method Post `
  -Uri "https://localhost:7078/api/auth/login" `
  -ContentType "application/json" `
  -Body (@{ email = "admin@example.test"; password = "<password>" } | ConvertTo-Json)

$headers = @{ Authorization = "Bearer $($login.accessToken)" }

Invoke-RestMethod `
  -Method Get `
  -Uri "https://localhost:7078/api/auth/me" `
  -Headers $headers
```

For LocalDB with a self-signed certificate, PowerShell may require:

```powershell
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
```

Use that only for local development.

## Run tests

```powershell
dotnet test FairHire.sln -c Release --nologo
```

With coverage:

```powershell
dotnet test FairHire.sln -c Release --nologo `
  --collect:"XPlat Code Coverage" `
  --results-directory TestResults
```

See [TESTING.md](TESTING.md) for the test map and limitations.

## Common tasks

### Apply a migration

```powershell
dotnet ef database update `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure
```

### Add a migration

```powershell
dotnet ef migrations add <MigrationName> `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure `
  --output-dir Data/Migrations
```

### Check for pending model changes

```powershell
dotnet ef migrations has-pending-model-changes `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure
```

### Generate an idempotent SQL script

```powershell
dotnet ef migrations script --idempotent `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure `
  --output migrations.sql
```

## Troubleshooting

### Startup fails with a JWT key error

```text
Jwt:SecretKey must contain at least 32 bytes. Set it with environment variables or user secrets.
```

Set `Jwt:SecretKey` through user secrets or `Jwt__SecretKey`. A short or empty key is rejected by design.

### Startup fails with `Connection string 'DefaultConnection' is not configured`

Set `ConnectionStrings:DefaultConnection` in configuration. The key name must be exact.

### `dotnet ef` cannot load the API host

Use `--startup-project FairHire.Infrastructure`. The design-time factory reads `ConnectionStrings:DefaultConnection` from configuration and environment variables.

### Debug tests fail with `0x800711C7`

Smart App Control can block loading the Debug test assembly on Windows. Use `-c Release`:

```powershell
dotnet test FairHire.sln -c Release --nologo
```

Debug build (`dotnet build FairHire.sln`) still succeeds.

### Login returns `401 invalid_credentials`

The response is intentionally generic. Check that:

- The account exists and is active.
- The password satisfies the policy at creation/reset time.
- The account is not locked out (5 failed attempts, 15-minute lockout).
- You are not rate limited (5 login requests per 10 minutes per IP).

### 429 Too Many Requests

The global limiter allows 200 requests per minute per identity or IP. Login allows 5 per 10 minutes per IP. Refresh/logout allow 30 per minute per IP. Wait for the `Retry-After` interval.

### Swagger is not available

Swagger is registered only when `ASPNETCORE_ENVIRONMENT=Development`. Confirm the environment and navigate to `/swagger`.

### HTTPS certificate warning

Use `dotnet dev-certs https --trust` or target the HTTP profile for local calls. Do not disable certificate validation outside local development.
