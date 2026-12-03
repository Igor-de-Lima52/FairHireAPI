# Security

This document describes the security controls implemented in FairHire and the limitations a reviewer should know about. It reflects the code, not an aspirational roadmap.

## Authentication

FairHire uses ASP.NET Core Identity for credential storage and JWT bearer tokens for API access. There are no cookies, sessions, or server-side access-token state.

### Access tokens

| Property | Value |
| --- | --- |
| Algorithm | HMAC-SHA256 (`HS256`), the only accepted algorithm |
| Signing key | `Jwt:SecretKey`, minimum 32 UTF-8 bytes, required at startup |
| Issuer / audience | `Jwt:Issuer` / `Jwt:Audience`, both validated |
| Lifetime | 15 minutes by default (`Jwt:ExpirationMinutes`) |
| Clock skew | `TimeSpan.Zero` |
| Claims | `sub` (user id), `jti` (unique token id), one `role` claim per role |
| Token storage in handler | Disabled (`SaveToken = false`) |
| Claim mapping | Disabled (`MapInboundClaims = false`) |

`NameClaimType` is `sub` and `RoleClaimType` is `role`, so authorization reads the custom claims directly. HTTPS metadata is required outside Development.

Access tokens cannot be revoked before expiry. Deactivating a user, changing a password, or revoking refresh tokens stops new tokens from being issued and invalidates refresh, but an already-issued access token remains valid until its 15-minute expiry. This is the standard trade-off for stateless JWTs. The short lifetime bounds the window.

### Refresh tokens

| Property | Value |
| --- | --- |
| Format | 64 cryptographically random bytes, Base64URL without padding (512 bits) |
| Storage | Uppercase SHA-256 hex hash only; the raw token is never persisted |
| Lifetime | 7 days by default (`Authentication:RefreshTokenLifetimeDays`, allowed 1–90) |
| Rotation | Every successful refresh revokes the old token and issues a replacement |
| Family tracking | Replacements keep the original `FamilyId` |
| Reuse detection | Presenting an already-revoked token revokes all active tokens for that user |
| Revocation triggers | Logout, password change, role/status changes that invalidate the session, reuse detection, account unavailable, expiry |

Refresh tokens are opaque bearer secrets. They are returned in the JSON response body, so clients must store them in memory or an OS-backed secure store, never in `localStorage` if avoidable.

Flow on refresh:

1. Hash the presented token and look it up.
2. Unknown hash → `401 invalid_refresh_token`.
3. Already revoked → revoke every active token for the user (`RefreshTokenReuseDetected`) and return `401`.
4. Expired → mark revoked (`Expired`) and return `401`.
5. Valid → revoke old (`Rotated`), create replacement in the same family, return new access and refresh tokens.

If the user is missing or inactive after rotation, all of the user's tokens are revoked (`AccountUnavailable`).

### Login, lockout, and enumeration resistance

- Login accepts email and password; email is trimmed before lookup.
- Unknown email, wrong password, inaccessible account, and locked account all return the same `401` and `invalid_credentials` result. The API does not reveal which condition occurred.
- Five failed attempts lock the account for 15 minutes. A successful login resets the failed count.
- Login is rate limited to 5 requests per 10 minutes per IP, independently of the account lockout.
- Email uniqueness is enforced by Identity. There is no email confirmation (`RequireConfirmedAccount = false`).

### Password policy

All password creation and reset paths enforce the Identity policy:

- Minimum length 12.
- At least one uppercase letter.
- At least one lowercase letter.
- At least one digit.
- At least one non-alphanumeric character.
- At least four distinct characters.

Changing a password requires the current password, revokes all refresh tokens for the user, and writes a `UserPasswordChanged` audit entry.

Administrator password resets also revoke all refresh tokens for the target user. They do not require the old password, which is why user management is restricted to `Admin`.

## Authorization

The API uses role-based policies. All roles are seeded; unknown roles are rejected by the user service.

Roles: `Recruiter`, `HRManager`, `Auditor`, `Admin`.

| Policy | Allowed roles | Used by |
| --- | --- | --- |
| `BlindScreeningRead` | Recruiter, HRManager, Admin | List/get blind profiles |
| `BlindScreeningEvaluate` | Recruiter, HRManager, Admin | Create blind profile, submit evaluation |
| `SelectionPipeline` | Recruiter, HRManager, Admin | List applications, advance stage, list events |
| `PipelineMetrics` | Recruiter, HRManager, Auditor, Admin | Pipeline summary metrics |
| `DiversityAnalytics` | HRManager, Auditor, Admin | Diversity metrics and report |
| `FairnessAuditWrite` | HRManager, Admin | Create criteria, update criteria, run audit |
| `FairnessAuditRead` | HRManager, Auditor, Admin | List criteria, get audit |
| `AuditLogsRead` | Auditor, Admin | Query audit logs |
| `UserManagement` | Admin | All user administration |

Authenticated-only endpoints:

- `GET /api/auth/me`
- `POST /api/auth/change-password`

Notes:

- `Recruiter` and `HRManager` deliberately cannot read audit logs.
- `Auditor` is read-only for pipeline metrics, diversity, fairness, and audit; the role has no write policy.
- `Admin` implicitly satisfies every policy.
- Retired roles take effect on the next token issue; an existing token carries its roles until expiry.

User-management safeguards in the service layer:

- An administrator cannot deactivate their own account.
- An administrator cannot remove their own `Admin` role.
- The last active administrator cannot be deactivated or stripped of `Admin`.
- Unknown roles are rejected with a `400` validation problem.

## Rate limiting

Fixed-window limiters with no queueing. Rejections return `429` with `application/problem+json`, a `retryAfterSeconds` extension, and a `Retry-After` header.

| Limiter | Partition key | Limit |
| --- | --- | --- |
| Global | Authenticated user name, else remote IP, else `anonymous` | 200 requests / 1 minute |
| `auth` (login) | Remote IP | 5 requests / 10 minutes |
| `token` (refresh, logout) | Remote IP | 30 requests / 1 minute |

The global limiter runs for every request. Login additionally uses the `auth` policy; refresh and logout additionally use the `token` policy.

## Transport and headers

- HTTPS redirection is always enabled.
- HSTS is enabled outside Development.
- Kestrel's `Server` header is disabled.
- Swagger UI and the OpenAPI document are registered only in Development.

Response headers added by `SecurityHeadersMiddleware`:

| Header | Value |
| --- | --- |
| `X-Content-Type-Options` | `nosniff` |
| `X-Frame-Options` | `DENY` |
| `Referrer-Policy` | `no-referrer` |
| `Permissions-Policy` | `camera=(), microphone=(), geolocation=()` |
| `Cache-Control` | `no-store` on `/api/auth` and `/api/users` |
| `Pragma` | `no-cache` on `/api/auth` and `/api/users` |

There is intentionally no `Content-Security-Policy` response header. The API returns JSON, and Swagger is development-only; if a browser UI is added later, define CSP there.

### CORS

- Policy name: `FairHireCors`.
- Origins come from `Cors:AllowedOrigins`.
- When the list is empty, no origins are allowed: cross-origin browser calls fail by default.
- Wildcards are not supported. List exact origins, for example `https://app.example.com`.
- Allowed headers and methods are unrestricted for listed origins.

## Error handling and information disclosure

`GlobalExceptionMiddleware` converts exceptions to RFC 7807 `application/problem+json`:

| Exception | Status | Title |
| --- | --- | --- |
| Application `ValidationException` / domain `ValidationException` | 400 | Validation failed |
| `DomainException` | 400 | Domain rule violation |
| `NotFoundException` | 404 | Resource not found |
| `ConflictException` | 409 | Conflict |
| `UnauthorizedAccessException` | 403 | Forbidden |
| `BadHttpRequestException` | 400 | Invalid request |
| Anything else | 500 | Unexpected error |

Each problem includes `traceId` and `timestamp`. Validation problems also include an `errors` map.

- In non-Development environments, `500` responses return a generic detail instead of the exception message.
- Unhandled exceptions are logged with stack traces server-side.
- The middleware does not write a body if the response has already started.
- Authentication failures are handled by the JWT handler and return `401`; the middleware does not convert them to `500`.

Do not return password values, raw refresh tokens, or PII in logs. The application logs exceptions and request metadata only.

## Data protection and privacy

### Blind screening

The blind profile is a separate table that intentionally excludes name, email, phone, CPF, address, birth date, gender, race/ethnicity, and disability fields.

Free-text `Education` and `ProfessionalSummary` are passed through `PiiSanitizer`:

- The candidate's exact full name, email, phone, and CPF are redacted case-insensitively.
- Email, CPF, and Brazilian phone patterns are replaced with `[REDACTED]`.
- Whitespace is collapsed and output is capped at 4000 characters.

Skills, certifications, and languages are copied as structured values. The evaluator sees only the anonymous code and the sanitized profile.

This is defense in depth, not a guarantee. Regex redaction can miss unusual formats or PII embedded in skill or certification text. Do not place identifiable data in those fields.

### Demographic data

`privacy.DiversitySurveys` is a separate schema and table keyed one-to-one to a candidate. Consent is enforced by a database check constraint: `ConsentRecorded = true` requires a `ConsentTimestamp`, and the inverse must also hold.

Diversity endpoints aggregate data and are restricted to `HRManager`, `Auditor`, and `Admin`. There is no endpoint that returns an individual candidate's survey. Small groups may still be inferable from aggregates; treat diversity output as sensitive.

### Audit trail

`audit.AuditLogs` records security-relevant events: user creation, role changes, status changes, password resets/changes, blind profile creation, evaluation submission, stage changes, criterion changes, fairness audits, and diversity access depending on the endpoint.

Audit records are append-only through the application. The read API supports filters and pagination and requires `AuditLogsRead`.

## Secrets and configuration

- `Jwt:SecretKey` is empty in committed configuration and must be supplied through environment variables, user secrets, or a secret manager.
- Startup fails fast if the key is missing or shorter than 32 bytes.
- The committed connection string uses Windows integrated authentication against LocalDB and contains no password.
- Never commit real credentials, API keys, or production connection strings.
- Rotate `Jwt:SecretKey` by deploying a new key. All existing access tokens become invalid immediately; refresh tokens remain valid and will mint tokens with the new key only after clients refresh, so plan a forced re-login for a clean rotation.
- Development admin seeding is opt-in and requires all three `Identity:DevelopmentAdmin` values. Do not enable it in shared or production environments.

## Injection and input handling

- Data access uses EF Core with parameterized queries; no raw SQL is constructed from user input.
- FluentValidation validates request shapes, lengths, ranges, and formats before services run.
- ASP.NET Core model binding rejects malformed JSON with `400` problem details.
- String properties have configured maximum lengths; overlong values fail validation rather than truncating silently.
- Enum values are bound from strings and invalid values are rejected.
- Pagination clamps page size to 100.

## Known limitations

- No multi-factor authentication.
- No email confirmation, password reset-by-email, or account recovery flow.
- No access-token denylist; revocation is bounded by the 15-minute lifetime.
- No per-user rate limit beyond the global partition key; authenticated requests are partitioned by user name.
- Refresh tokens are bearer secrets and rely on client-side secure storage.
- No automatic PII detection or DLP in free-text fields.
- Swagger is available without authentication in Development. Do not expose a Development instance publicly.
- There is no API versioning or deprecation policy yet.

## Reporting a vulnerability

Do not open a public issue for a suspected vulnerability. Report it privately to the repository owner with reproduction steps, affected endpoint, and impact. Include the `traceId` from the response if available.
