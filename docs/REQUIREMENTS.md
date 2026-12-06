# Requirements and Traceability

This catalog records what the current codebase implements, what is partial, and what is missing. It is derived from the controllers, services, validators, domain rules, EF configuration, and tests. It is not a forward-looking product roadmap.

Status meanings:

- **Implemented** — exposed over HTTP and covered by tests.
- **Partial** — some layers exist but there is no complete user-facing path.
- **Not implemented** — absent.

## Actors

| Role | Intended responsibilities |
| --- | --- |
| `Recruiter` | Screens candidates blind, moves applications through stages, views pipeline. |
| `HRManager` | Everything a Recruiter does plus diversity analytics, fairness criteria, fairness audits. |
| `Auditor` | Read-only access to pipeline metrics, diversity analytics, fairness results, and audit logs. |
| `Admin` | Full access including user management. |

Unauthenticated callers can log in, refresh, and log out. All other endpoints require a bearer token.

## Functional requirements

### Authentication and session management

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-AUTH-01 | A user can log in with email and password and receives an access token, refresh token, and expirations. | Implemented | `POST /api/auth/login`; `AuthenticationService.LoginAsync`; `ApiAuthenticationTests` |
| FR-AUTH-02 | Invalid email, wrong password, inactive account, and locked account produce the same generic `401 invalid_credentials`. | Implemented | `UserAccountStore.VerifyCredentialsAsync`; `AuthController.Login` |
| FR-AUTH-03 | Five failed attempts lock an account for 15 minutes; a successful login resets the counter. | Implemented | Identity options in `Infrastructure/DependencyInjection.cs` |
| FR-AUTH-04 | Access tokens are HS256 JWTs with `sub`, `jti`, `role`, issuer, audience, and a 15-minute lifetime. | Implemented | `JwtTokenGenerator`; `JwtConfiguration` |
| FR-AUTH-05 | A valid refresh token returns a new access token and a rotated refresh token. | Implemented | `POST /api/auth/refresh`; `RefreshTokenStore.RotateAsync` |
| FR-AUTH-06 | Reusing a revoked refresh token revokes all active tokens for that user. | Implemented | `RefreshTokenStore.RotateAsync`; `RefreshTokenStoreTests` |
| FR-AUTH-07 | Logout revokes the supplied refresh token and is idempotent. | Implemented | `POST /api/auth/logout`; `RefreshTokenStore.RevokeAsync` |
| FR-AUTH-08 | An authenticated user can change their own password by supplying the current password. | Implemented | `POST /api/auth/change-password`; `AuthenticationService.ChangePasswordAsync` |
| FR-AUTH-09 | Changing or resetting a password revokes all refresh tokens for the user and writes an audit entry. | Implemented | `AuthenticationService`; `UserManagementService` |
| FR-AUTH-10 | An authenticated user can read their id, email, display name, roles, and active flag. | Implemented | `GET /api/auth/me`; `ApiAuthenticationTests` |
| FR-AUTH-11 | Password policy: 12+ characters, upper, lower, digit, non-alphanumeric, 4+ unique characters. | Implemented | Identity options; `IdentityValidatorTests` |
| FR-AUTH-12 | Login is limited to 5 requests per 10 minutes per IP; refresh/logout to 30 per minute per IP. | Implemented | `RateLimitingConfiguration` |

### User administration

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-USER-01 | An Admin can create a user with email, display name, password, and one or more valid roles. | Implemented | `POST /api/users`; `CreateUserRequestValidator` |
| FR-USER-02 | A new user gets `201 Created` with a `Location` header targeting the user resource. | Implemented | `UsersController.Create` |
| FR-USER-03 | Users are unique by email; duplicates return `409`. | Implemented | Identity `RequireUniqueEmail`; `UserAccountStore.CreateAsync` |
| FR-USER-04 | An Admin can list users with page, page size, search, active flag, and role filters. | Implemented | `GET /api/users`; `UserQueryValidator` |
| FR-USER-05 | An Admin can fetch a single user; unknown ids return `404 user_not_found`. | Implemented | `GET /api/users/{id}` |
| FR-USER-06 | An Admin can update a user's display name. | Implemented | `PUT /api/users/{id}` |
| FR-USER-07 | An Admin can replace a user's complete role set. | Implemented | `PUT /api/users/{id}/roles` |
| FR-USER-08 | Replacing roles revokes all of the target user's refresh tokens. | Implemented | `UserManagementService.ReplaceRolesAsync` |
| FR-USER-09 | An Admin can activate or deactivate a user with `PATCH`, not `PUT`. | Implemented | `PATCH /api/users/{id}/status` |
| FR-USER-10 | Deactivation revokes all of the target user's refresh tokens and records `DeactivatedAtUtc`. | Implemented | `UserManagementService.SetStatusAsync`; `RefreshTokenStore` |
| FR-USER-11 | An Admin can reset another user's password without the old password. | Implemented | `POST /api/users/{id}/reset-password` |
| FR-USER-12 | An Admin cannot deactivate their own account. | Implemented | `UserManagementService.SetStatusAsync` |
| FR-USER-13 | An Admin cannot remove their own Admin role. | Implemented | `UserManagementService.ReplaceRolesAsync` |
| FR-USER-14 | The last active Admin cannot be deactivated or lose the Admin role. | Implemented | `UserAccountStore.IsLastActiveAdminAsync`; `UserManagementServiceTests` |
| FR-USER-15 | Role names are exact (`Recruiter`, `HRManager`, `Auditor`, `Admin`); unknown roles are rejected. | Implemented | `AppRoles`; `EnsureRolesExistAsync` |
| FR-USER-16 | Every user mutation writes an audit log entry naming the actor. | Implemented | `UserManagementService.AddAuditAsync` |

### Jobs, candidates, and applications

| ID | Requirement | Status | Notes |
| --- | --- | --- | --- |
| FR-CORE-01 | Jobs have title, description, department, location, status, and timestamps. | Partial | Domain and persistence exist; no job HTTP endpoints. |
| FR-CORE-02 | Candidates have identity, contact, and optional CPF data with normalized uniqueness. | Partial | Domain and persistence exist; no candidate HTTP endpoints. |
| FR-CORE-03 | Candidates can have profiles with education, experience, summary, skills, certifications, and languages. | Partial | Domain and persistence exist; no profile HTTP endpoints. |
| FR-CORE-04 | Applications link a candidate and a job and start in `Applied` / `Active`. | Partial | Domain and persistence exist; no application creation or listing endpoint. |
| FR-CORE-05 | Two sample jobs and six weighted criteria can be seeded in Development. | Implemented | `DatabaseSeeder`; [DEMO.md](DEMO.md) adds a candidate/application bootstrap. |
| FR-CORE-06 | Candidate email is unique case-insensitively; CPF is unique when present. | Implemented | Computed columns and filtered unique indexes; `FairHireDbContextModelTests` |

Consequence: blind screening and pipeline endpoints require an existing application. The shipped seeder does not create one, and there is no HTTP endpoint to create one. Use the SQL bootstrap in [DEMO.md](DEMO.md) for demonstrations.

### Blind screening

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-BLIND-01 | A recruiter can create a blind profile for an application. | Implemented | `POST /api/blind-profiles` |
| FR-BLIND-02 | Creation is idempotent per application: the first call returns `201`, repeats return `200` with the same profile. | Implemented | `BlindScreeningService.CreateBlindProfileWithResultAsync` |
| FR-BLIND-03 | The blind profile excludes name, email, phone, CPF, address, birth date, gender, race/ethnicity, and disability. | Implemented | `BlindProfile` schema; `BlindProfileDto`; `ArchitectureTests` |
| FR-BLIND-04 | Each blind profile gets a unique anonymous candidate code. | Implemented | `AnonymousCodeGenerator`; unique index; retry limit of 5 |
| FR-BLIND-05 | Free-text education and summary are sanitized: exact candidate name/email/phone/CPF removed, email/CPF/phone patterns replaced, whitespace collapsed, 4000-character cap. | Implemented | `PiiSanitizer`; `PiiSanitizerTests` |
| FR-BLIND-06 | Skills, certifications, and languages are copied from the candidate profile into the blind profile. | Implemented | `BlindScreeningService` |
| FR-BLIND-07 | A user can fetch or list blind profiles with pagination and an evaluation-status filter. | Implemented | `GET /api/blind-profiles`, `GET /api/blind-profiles/{applicationId}` |
| FR-BLIND-08 | An evaluator can submit technical, experience, problem-solving, and communication scores from 0 to 10 plus optional feedback. | Implemented | `POST /api/blind-profiles/{applicationId}/evaluations` |
| FR-BLIND-09 | Overall score is the mean of the four scores rounded to two decimals. | Implemented | `EvaluationScoreRules.CalculateOverallScore`; `CandidateEvaluationTests` |
| FR-BLIND-10 | Evaluations require an existing application and write an audit entry. | Implemented | `BlindScreeningService.SubmitEvaluationAsync` |
| FR-BLIND-11 | Evaluations are not deduplicated; the same evaluator can submit multiple evaluations for an application. | Implemented (limitation) | No uniqueness rule is configured. |

### Selection pipeline

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-PIPE-01 | A recruiter can list applications with page, page size, stage, status, and job filters. | Implemented | `GET /api/pipeline` |
| FR-PIPE-02 | A recruiter can advance an application to an allowed next stage. | Implemented | `POST /api/applications/{applicationId}/stage` |
| FR-PIPE-03 | Transitions are: Applied→Screening or Rejected; Screening→Interview or Rejected; Interview→Assessment or Rejected; Assessment→FinalReview or Rejected; FinalReview→Hired or Rejected. | Implemented | `ApplicationStageRules`; `ApplicationStageRulesTests` |
| FR-PIPE-04 | Rejecting requires a non-empty reason. | Implemented | `ApplicationStageRules`; `AdvanceApplicationStageRequestValidator` |
| FR-PIPE-05 | `Hired` and `Rejected` are terminal; same-stage transitions are rejected. | Implemented | `ApplicationStageRules` |
| FR-PIPE-06 | Stage changes update status: `Hired` → `Hired`, `Rejected` → `Rejected`, otherwise `Active`. | Implemented | `ApplicationStageRules.GetStatusForStage` |
| FR-PIPE-07 | Each transition appends a `PipelineEvent` with previous stage, new stage, actor, reason, notes, and timestamp. | Implemented | `PipelineEvent.Create`; `SelectionPipelineService.AdvanceStageAsync` |
| FR-PIPE-08 | A user can read the ordered stage history for an application. | Implemented | `GET /api/applications/{applicationId}/history` |
| FR-PIPE-09 | A user can read pipeline totals, active/hired/rejected counts, per-stage counts, and adjacent-stage conversion rates. | Implemented | `GET /api/pipeline/metrics`; `SelectionPipelineService` |
| FR-PIPE-10 | Pipeline metrics are global, not scoped to a job or date range, and are based on current stage, not cohort history. | Implemented (limitation) | `GetPipelineMetricsAsync` |

### Diversity analytics

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-DIV-01 | Only surveys with recorded consent are included in analytics. | Implemented | `DiversityAnalyticsService.BuildDiversityMetricsAsync` |
| FR-DIV-02 | Analytics cover gender, race/ethnicity, and disability status. | Implemented | `Dimensions` in `DiversityAnalyticsService` |
| FR-DIV-03 | A group is reported only when it has at least 5 consenting applications at the stage. | Implemented | `MinimumGroupSize = 5` |
| FR-DIV-04 | Blank demographic values are grouped as `Not informed`. | Implemented | `NormalizeGroup` |
| FR-DIV-05 | Job funnel report returns application count, candidates per stage, conversion rates, and diversity metrics. | Implemented | `GET /api/jobs/{jobId}/diversity/funnel` |
| FR-DIV-06 | Job comparison returns diversity metrics with a suppression disclaimer. | Implemented | `GET /api/jobs/{jobId}/diversity/comparison` |
| FR-DIV-07 | A paginated flat report can be filtered by stage and requires `jobId`. | Implemented | `GET /api/diversity/report?jobId=...` |
| FR-DIV-08 | No endpoint returns an individual candidate's survey responses. | Implemented | No such endpoint; `ArchitectureTests` |
| FR-DIV-09 | A candidate can submit demographic survey data with consent. | Not implemented | Entity and persistence exist; no HTTP endpoint. |
| FR-DIV-10 | Analysts can compare diversity across jobs. | Not implemented | Comparison is within one job. |
| FR-DIV-11 | Small groups are statistically suppressed, but complementary suppression across cells is absent. | Partial | Minimal cell suppression only; differencing attacks remain possible. |

### Fairness audit and criteria

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-FAIR-01 | An HRManager or Admin can create a weighted criterion for a job. | Implemented | `POST /api/jobs/{jobId}/criteria` |
| FR-FAIR-02 | Criterion names are unique per job, case-insensitively; duplicates return `409`. | Implemented | `CreateCriterionAsync`; `UpdateCriterionAsync` |
| FR-FAIR-03 | Weight must be greater than 0 and at most 100. | Implemented | Validators; domain rule; check constraint |
| FR-FAIR-04 | Active criteria weights cannot exceed 100 in total. | Implemented | `EnsureActiveTotal` |
| FR-FAIR-05 | Criteria can be listed and updated, including activation. | Implemented | `GET`/`PUT /api/jobs/{jobId}/criteria/{criterionId}` |
| FR-FAIR-06 | Criteria cannot be deleted; deactivate them instead. | Implemented (limitation) | No `DELETE` route. |
| FR-FAIR-07 | A fairness audit returns findings for: no criteria, no active criteria, active total not equal to 100, only one active criterion, duplicate names, or active criteria missing descriptions. | Implemented | `POST /api/jobs/{jobId}/fairness-audit` |
| FR-FAIR-08 | The audit is a heuristic review prompt, not a legal or statistical conclusion. | Implemented | Disclaimer returned by disparity endpoint. |
| FR-FAIR-09 | Audit runs are persisted as immutable snapshots. | Not implemented | Findings are computed on demand and not stored. |
| FR-FAIR-10 | Statistical disparity analysis by protected group is available. | Partial | The `/disparities` endpoint only wraps criteria findings with a disclaimer; it does not compute statistical disparities. |
| FR-FAIR-11 | Criterion create/update writes an audit entry. | Implemented | `SelectionCriterionCreated`, `SelectionCriterionUpdated` |
| FR-FAIR-12 | The fairness audit endpoint is read-only and available to HRManager, Auditor, and Admin. | Implemented | Uses `FairnessAuditRead`; runs no writes. |

### Audit logs

| ID | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| FR-AUD-01 | An Auditor or Admin can query audit logs with pagination. | Implemented | `GET /api/audit-logs` |
| FR-AUD-02 | Filters include actor id, action, entity type, from, and to. | Implemented | `AuditLogQuery` |
| FR-AUD-03 | `from` must not be after `to`. | Implemented | `AuditLogQueryValidator` |
| FR-AUD-04 | Security-relevant mutations write audit entries. | Implemented | Services create `AuditLog` rows |
| FR-AUD-05 | Audit rows are immutable and cannot be edited or deleted through the API. | Implemented | No routes; append-only usage |
| FR-AUD-06 | Audit log reads are themselves audited. | Not implemented | Reading audit logs does not write an audit entry. |
| FR-AUD-07 | Audit details are tamper-evident (hash chain or signing). | Not implemented | Plain rows; database access controls are the only protection. |

## Non-functional requirements

| ID | Requirement | Status | Notes |
| --- | --- | --- | --- |
| NFR-01 | Layered architecture with inward dependencies. | Implemented | API → Application → Domain; Infrastructure implements Application. Enforced by `ArchitectureTests`. |
| NFR-02 | Controllers never return sensitive domain entities. | Implemented | DTO mapping; `ArchitectureTests`. |
| NFR-03 | Request validation uses FluentValidation before service logic. | Implemented | Validators registered in `Application/DependencyInjection.cs`. |
| NFR-04 | Errors use RFC 7807 problem details with `traceId` and `timestamp`. | Implemented | `GlobalExceptionMiddleware`. |
| NFR-05 | JSON is camelCase, omits nulls, and serializes enums as strings. | Implemented | `ServiceCollectionExtensions`. |
| NFR-06 | HTTPS redirection always; HSTS outside Development. | Implemented | `WebApplicationExtensions`. |
| NFR-07 | Security headers: nosniff, DENY framing, no-referrer, restrictive permissions policy. | Implemented | `SecurityHeadersMiddleware`. |
| NFR-08 | Auth and user responses are not cached. | Implemented | `Cache-Control: no-store`, `Pragma: no-cache`. |
| NFR-09 | CORS is deny-by-default with an explicit origin allow-list. | Implemented | `CorsConfiguration`. |
| NFR-10 | Rate limiting is partitioned and returns `429` with `Retry-After`. | Implemented | `RateLimitingConfiguration`. |
| NFR-11 | Database access is parameterized through EF Core; no user-built SQL. | Implemented | Repository implementation. |
| NFR-12 | Pagination defaults to 20 and clamps to 100. | Implemented | `PaginationRequest`. |
| NFR-13 | Migrations are versioned and checked into source control. | Implemented | Two migrations; [DATABASE.md](DATABASE.md). |
| NFR-14 | Swagger/OpenAPI is available in Development only. | Implemented | `WebApplicationExtensions`. |
| NFR-15 | API XML documentation is generated for Swagger. | Implemented | `GenerateDocumentationFile=true` in `FairHire.API.csproj`. |
| NFR-16 | Secrets are not committed; JWT key is required at startup. | Implemented | `JwtConfiguration`; [SECURITY.md](SECURITY.md). |
| NFR-17 | Health endpoint is available without authentication. | Implemented | `/health`. |
| NFR-18 | Logging does not include secrets or raw tokens. | Implemented by inspection | Exception logging only; no token logging found. |
| NFR-19 | Test suite is deterministic and database-independent by default. | Implemented | InMemory provider and fakes; [TESTING.md](TESTING.md). |
| NFR-20 | Coverage threshold enforced in CI. | Not implemented | No threshold; last recorded ~50.4% line / 50.0% branch. |
| NFR-21 | API versioning and deprecation policy. | Not implemented | No version segment or headers. |
| NFR-22 | OpenTelemetry metrics/tracing and structured log sink. | Not implemented | `traceId` is surfaced, but no exporter is configured. |

## Cross-cutting business rules

| ID | Rule |
| --- | --- |
| BR-01 | An application starts at `Applied` with status `Active`. |
| BR-02 | Only the configured forward transitions and rejection are allowed; terminal stages cannot change. |
| BR-03 | A rejection requires a reason of at most 500 characters. |
| BR-04 | Blind profiles are one-to-one with applications and one-way created from a candidate profile. |
| BR-05 | Anonymous codes are unique. |
| BR-06 | Evaluation scores are 0–10; overall is their mean rounded to two decimals. |
| BR-07 | Active criteria weights must never exceed 100; an audit flags totals other than 100. |
| BR-08 | Criterion weight is exclusive of 0 and inclusive of 100. |
| BR-09 | Diversity metrics require consent and a group size of at least 5. |
| BR-10 | Demographic values are isolated in the `privacy` schema and never returned individually. |
| BR-11 | Refresh tokens are single-use and rotate on every refresh. |
| BR-12 | The last active Admin must remain active and hold the Admin role. |
| BR-13 | Audit rows are append-only through the application. |

## Out of scope or missing

- Job create/update/list/close endpoints.
- Candidate create/update/list endpoints and candidate profile management endpoints.
- Application create/list/detail endpoints and withdrawal.
- Diversity survey submission or consent management endpoints.
- Criteria deletion and criterion reordering.
- Persisted fairness audit snapshots and statistical disparity computation.
- Offer management, interviews, assessments, and notifications.
- Email delivery, email confirmation, password recovery, and MFA.
- API versioning, bulk operations, and exports (CSV/PDF).
- Multi-tenancy and per-organization isolation.
- Rate-limit configuration through options rather than constants.
- Automated CI pipeline definition in the repository.

## Documentation deliverable

The repository includes the following documentation:

| Document | Purpose |
| --- | --- |
| [API.md](API.md) | Endpoint reference, auth matrix, payloads, errors, enums. |
| [DATABASE.md](DATABASE.md) | Schemas, tables, constraints, relationships, migrations, seeding. |
| [SETUP.md](SETUP.md) | Prerequisites, configuration, database setup, run and troubleshoot. |
| [SECURITY.md](SECURITY.md) | Authentication, authorization, rate limits, headers, privacy, limitations. |
| [TESTING.md](TESTING.md) | Test commands, inventory, coverage, gaps. |
| [REQUIREMENTS.md](REQUIREMENTS.md) | This traceability catalog. |
| [DEMO.md](DEMO.md) | End-to-end demonstration with sample data bootstrap. |

## Traceability summary

| Module | Endpoints | Primary tests |
| --- | --- | --- |
| Auth | `/api/auth/*` | `AuthenticationServiceTests`, `AuthControllerTests`, `ApiAuthenticationTests`, `ApiAccountSecurityTests` |
| Users | `/api/users*` | `UserManagementServiceTests`, `UsersControllerTests`, `ApiAccountSecurityTests` |
| Blind screening | `/api/blind-profiles*` | `BlindScreeningServiceTests`, `BlindScreeningControllerTests`, `PiiSanitizerTests`, `ArchitectureTests` |
| Pipeline | `/api/pipeline*`, `/api/applications/*` | `SelectionPipelineServiceTests`, `SelectionPipelineControllerTests`, `ApplicationStageRulesTests` |
| Diversity | `/api/jobs/{jobId}/diversity/*`, `/api/diversity/report` | `DiversityAnalyticsServiceTests`, `DiversityAnalyticsControllerTests` |
| Fairness | `/api/jobs/{jobId}/criteria*`, `/api/jobs/{jobId}/fairness-audit`, `/api/jobs/{jobId}/disparities` | `FairnessAuditServiceTests`, `FairnessAuditControllerTests` |
| Audit logs | `/api/audit-logs` | `FairnessAuditServiceTests`, `FairnessAuditControllerTests` |
| Persistence |  | `FairHireDbContextModelTests`, `MigrationTests`, `RefreshTokenStoreTests` |
