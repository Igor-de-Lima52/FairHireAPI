# FairHire API Reference

This document describes the HTTP API implemented by `FairHire.API`. It is generated from the controllers and application services in this repository. If this document and the code disagree, the code is authoritative.

## Conventions

| Item | Value |
| --- | --- |
| Base URL (development) | `https://localhost:<port>` |
| API version | `v1` (single unversioned route set under `/api`) |
| Request content type | `application/json` |
| Response content type | `application/json`; errors use `application/problem+json` |
| JSON naming | `camelCase` |
| Enums | Serialized as strings, for example `"Screening"` |
| Null values | Omitted from responses (`DefaultIgnoreCondition = WhenWritingNull`) |
| Dates | ISO 8601 UTC, for example `2026-12-03T21:53:41Z` |
| Authentication | JWT bearer token in `Authorization: Bearer <token>` |

Swagger UI is enabled only in Development at `/swagger`. The OpenAPI document is at `/swagger/v1/swagger.json`. A health check is available at `/health` and does not require authentication.

## Authentication flow

1. `POST /api/auth/login` with an Admin-provisioned email and password.
2. Store the returned `accessToken` and `refreshToken`. The access token expires after 15 minutes by default.
3. Send `Authorization: Bearer <accessToken>` on protected requests.
4. Before the access token expires, call `POST /api/auth/refresh` with the refresh token to rotate the token pair.
5. Call `POST /api/auth/logout` with the refresh token to revoke it. Access tokens remain valid until they expire.

There is no public registration, email confirmation, MFA, or external identity provider. An Admin must create accounts through `/api/users`.

### Token response

```json
{
  "accessToken": "<jwt>",
  "accessTokenExpiresAtUtc": "2026-12-03T22:08:41Z",
  "refreshToken": "<opaque-refresh-token>",
  "refreshTokenExpiresAtUtc": "2026-12-10T21:53:41Z"
}
```

The access token contains only `sub` (user id), `jti` (token id), and one or more `role` claims. It never contains a name, email, candidate identifier, or demographic data.

## Authorization policies

Roles: `Recruiter`, `HRManager`, `Auditor`, `Admin`.

| Policy | Allowed roles | Used by |
| --- | --- | --- |
| `BlindScreeningRead` | Recruiter, HRManager, Admin | Blind profile reads and listing |
| `BlindScreeningEvaluate` | Recruiter, HRManager, Admin | Blind profile creation and evaluation |
| `SelectionPipeline` | Recruiter, HRManager, Admin | Stage advancement and history |
| `PipelineMetrics` | Recruiter, HRManager, Auditor, Admin | Pipeline listing and metrics |
| `DiversityAnalytics` | HRManager, Auditor, Admin | All diversity endpoints |
| `FairnessAuditWrite` | HRManager, Admin | Criterion create/update |
| `FairnessAuditRead` | HRManager, Auditor, Admin | Criteria reads, fairness audit, disparities |
| `AuditLogsRead` | Auditor, Admin | Audit log queries |
| `UserManagement` | Admin | All `/api/users` endpoints |

## Pagination

Responses that return a page use this shape:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalItems": 0,
  "totalPages": 0
}
```

`totalPages` is `ceil(totalItems / pageSize)` and is `0` when there are no items.

Behavior differs by endpoint:

- Endpoints backed by `PaginationRequest` (blind profiles, pipeline, audit logs, diversity report) coerce `page < 1` to `1`, coerce `pageSize < 1` to `20`, and cap `pageSize` at `100`.
- `GET /api/users` validates `page >= 1` and `1 <= pageSize <= 100` and returns `400` for invalid values.

## Error contract

Handled exceptions are converted to `ProblemDetails` by `GlobalExceptionMiddleware`:

```json
{
  "type": null,
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/users",
  "traceId": "0HN...",
  "timestamp": "2026-12-03T21:53:41.0000000+00:00",
  "errors": {
    "password": ["The password must be at least 12 characters."]
  }
}
```

| Status | Title | Typical cause |
| --- | --- | --- |
| 400 | Validation failed / Domain rule violation / Invalid request | FluentValidation failure, domain invariant, malformed body |
| 401 | Invalid credentials / Invalid refresh token | Failed login, invalid/expired refresh token, missing or invalid bearer token |
| 403 | Forbidden | Authenticated but missing the required role |
| 404 | Resource not found | Unknown application, job, criterion, or user |
| 409 | Conflict | Duplicate criterion name, duplicate user email, last-Admin protection |
| 429 | Too many requests | Rate limit exceeded; includes `Retry-After` when available |
| 500 | Unexpected error | Unhandled exception; details are hidden outside Development |

Auth and user endpoints add a `code` extension:

- Login: `invalid_credentials` (the same code is returned for unknown users, wrong passwords, inactive accounts, and lockouts).
- Refresh: `invalid_refresh_token`.
- `GET /api/auth/me`: `account_unavailable`.
- `GET /api/users/{id}` not found: `user_not_found`.

Validation errors use an `errors` object keyed by field name.

## Enumerations

| Enum | Values |
| --- | --- |
| `JobStatus` | `Draft`, `Open`, `Paused`, `Closed`, `Archived` |
| `ApplicationStage` | `Applied`, `Screening`, `Interview`, `Assessment`, `FinalReview`, `Hired`, `Rejected` |
| `ApplicationStatus` | `Active`, `Hired`, `Rejected`, `Withdrawn` |
| `EvaluationStatus` | `Pending`, `InProgress`, `Completed` |

## Endpoint summary

| Method | Route | Policy | Rate limit |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | Anonymous | 5 requests / 10 minutes per IP |
| POST | `/api/auth/refresh` | Anonymous | 30 requests / minute per IP |
| POST | `/api/auth/logout` | Anonymous | 30 requests / minute per IP |
| POST | `/api/auth/change-password` | Authenticated | Global 200 / minute |
| GET | `/api/auth/me` | Authenticated | Global 200 / minute |
| GET | `/api/users` | `UserManagement` | Global 200 / minute |
| GET | `/api/users/{id}` | `UserManagement` | Global 200 / minute |
| POST | `/api/users` | `UserManagement` | Global 200 / minute |
| PUT | `/api/users/{id}` | `UserManagement` | Global 200 / minute |
| PUT | `/api/users/{id}/roles` | `UserManagement` | Global 200 / minute |
| PATCH | `/api/users/{id}/status` | `UserManagement` | Global 200 / minute |
| POST | `/api/users/{id}/reset-password` | `UserManagement` | Global 200 / minute |
| POST | `/api/blind-profiles` | `BlindScreeningEvaluate` | Global 200 / minute |
| GET | `/api/blind-profiles/{applicationId}` | `BlindScreeningRead` | Global 200 / minute |
| GET | `/api/blind-profiles` | `BlindScreeningRead` | Global 200 / minute |
| POST | `/api/blind-profiles/{applicationId}/evaluations` | `BlindScreeningEvaluate` | Global 200 / minute |
| POST | `/api/applications/{applicationId}/stage` | `SelectionPipeline` | Global 200 / minute |
| GET | `/api/applications/{applicationId}/history` | `SelectionPipeline` | Global 200 / minute |
| GET | `/api/pipeline` | `PipelineMetrics` | Global 200 / minute |
| GET | `/api/pipeline/metrics` | `PipelineMetrics` | Global 200 / minute |
| GET | `/api/jobs/{jobId}/diversity/funnel` | `DiversityAnalytics` | Global 200 / minute |
| GET | `/api/jobs/{jobId}/diversity/comparison` | `DiversityAnalytics` | Global 200 / minute |
| GET | `/api/diversity/report?jobId={jobId}` | `DiversityAnalytics` | Global 200 / minute |
| POST | `/api/jobs/{jobId}/criteria` | `FairnessAuditWrite` | Global 200 / minute |
| GET | `/api/jobs/{jobId}/criteria` | `FairnessAuditRead` | Global 200 / minute |
| PUT | `/api/jobs/{jobId}/criteria/{criterionId}` | `FairnessAuditWrite` | Global 200 / minute |
| POST | `/api/jobs/{jobId}/fairness-audit` | `FairnessAuditRead` | Global 200 / minute |
| GET | `/api/jobs/{jobId}/disparities` | `FairnessAuditRead` | Global 200 / minute |
| GET | `/api/audit-logs` | `AuditLogsRead` | Global 200 / minute |

The global fixed-window limiter applies to every request and allows 200 requests per minute per authenticated identity or IP address. Rejections return `429` with `application/problem+json` and a `Retry-After` header when the limiter exposes it.

## Authentication endpoints

### POST /api/auth/login

Anonymous. Rate limited to 5 requests per 10 minutes per IP.

Request:

```json
{
  "email": "admin@example.test",
  "password": "<password>"
}
```

| Status | Body | Notes |
| --- | --- | --- |
| 200 | `TokenResponse` | Access and refresh tokens issued. |
| 400 | ProblemDetails | Missing or malformed email/password. |
| 401 | ProblemDetails with `code: invalid_credentials` | Generic failure for every credential problem. |
| 429 | ProblemDetails | Rate limit exceeded. |

### POST /api/auth/refresh

Anonymous. Rate limited to 30 requests per minute per IP.

Request:

```json
{ "refreshToken": "<opaque-refresh-token>" }
```

| Status | Body | Notes |
| --- | --- | --- |
| 200 | `TokenResponse` | Refresh token rotated and a new access token issued. |
| 400 | ProblemDetails | Empty refresh token. |
| 401 | ProblemDetails with `code: invalid_refresh_token` | Unknown, expired, revoked, or reused token. Reuse revokes all active tokens for that user. |
| 429 | ProblemDetails | Rate limit exceeded. |

### POST /api/auth/logout

Anonymous. Rate limited to 30 requests per minute per IP.

Request:

```json
{ "refreshToken": "<opaque-refresh-token>" }
```

Returns `204 No Content`. Unknown or already revoked tokens are ignored. Access tokens are not revoked.

### POST /api/auth/change-password

Authenticated. Changes the current user's password and revokes all refresh tokens for that user.

Request:

```json
{
  "currentPassword": "<current>",
  "newPassword": "<new-password>"
}
```

| Status | Body | Notes |
| --- | --- | --- |
| 204 | none | Password changed. |
| 400 | ProblemDetails | Validation failure or incorrect current password (`errors.currentPassword`). |
| 401 | framework response | Missing or invalid bearer token. |

The new password must be 12–256 characters, different from the current password, and satisfy the Identity password policy (upper, lower, digit, non-alphanumeric, at least four unique characters).

### GET /api/auth/me

Authenticated. Returns the current user.

```json
{
  "userId": "00000000-0000-0000-0000-000000000000",
  "email": "admin@example.test",
  "displayName": "Development Administrator",
  "roles": ["Admin"],
  "isActive": true
}
```

Returns `401` with `code: account_unavailable` when the account no longer exists or is inactive.

## User management endpoints

All user endpoints require the `UserManagement` policy (`Admin`). Responses include `Cache-Control: no-store` and `Pragma: no-cache`.

### GET /api/users

| Query parameter | Type | Default | Notes |
| --- | --- | --- | --- |
| `page` | int | 1 | Must be at least 1. |
| `pageSize` | int | 20 | Must be 1–100. |
| `search` | string | null | Case-insensitive match on email or display name; max 200 characters. |
| `isActive` | bool | null | Optional active-state filter. |
| `role` | string | null | One of the four role names. |

Returns `PagedResult<UserDto>`:

```json
{
  "items": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "email": "admin@example.test",
      "displayName": "Development Administrator",
      "isActive": true,
      "roles": ["Admin"],
      "createdAtUtc": "2026-12-03T21:53:41Z",
      "lastLoginAtUtc": null,
      "deactivatedAtUtc": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

### GET /api/users/{id}

Returns `200` with `UserDto`, or `404` with `code: user_not_found`.

### POST /api/users

Request:

```json
{
  "email": "recruiter@example.test",
  "displayName": "Recruiter",
  "password": "<initial-password>",
  "roles": ["Recruiter"]
}
```

Returns `201 Created` with a `Location` header pointing to `/api/users/{id}`.

| Status | Notes |
| --- | --- |
| 400 | Invalid email, display name, password, role, duplicate roles, or password policy failure. |
| 409 | A user with this email already exists. |

### PUT /api/users/{id}

Request: `{ "displayName": "New Name" }`

Returns `200` with `UserDto`, or `404`.

### PUT /api/users/{id}/roles

Replaces the user's roles and revokes all refresh tokens for that user.

Request: `{ "roles": ["HRManager", "Auditor"] }`

| Status | Notes |
| --- | --- |
| 200 | Updated `UserDto`. |
| 400 | Empty, unknown, or duplicate roles. |
| 404 | Unknown user. |
| 409 | Removing your own Admin role, or removing Admin from the last active Admin. |

### PATCH /api/users/{id}/status

Request: `{ "isActive": false }`

Deactivation revokes all refresh tokens for the user.

| Status | Notes |
| --- | --- |
| 200 | Updated `UserDto`. |
| 404 | Unknown user. |
| 409 | Deactivating your own account, or deactivating the last active Admin. |

### POST /api/users/{id}/reset-password

Request: `{ "newPassword": "<new-password>" }`

Returns `204 No Content`. Resets the password, revokes all refresh tokens, and records an audit entry. Returns `400` for policy failures and `404` for unknown users.

## Blind screening endpoints

Blind profiles never expose candidate name, email, phone, CPF, address, birth date, gender, race/ethnicity, disability status, or candidate id. The anonymous code is generated with `RandomNumberGenerator`, starts with `ANON-`, and is unique.

### POST /api/blind-profiles

Creates a blind profile for an existing application, or returns the existing profile. The call is idempotent per application.

Request: `{ "applicationId": "<guid>" }`

| Status | Body | Notes |
| --- | --- | --- |
| 201 | `BlindProfileDto` | Profile created; `Location` points to the GET route. |
| 200 | `BlindProfileDto` | Profile already existed. |
| 400 | ProblemDetails | Empty application id. |
| 404 | ProblemDetails | Application, candidate, or candidate profile not found. |

`BlindProfileDto`:

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "applicationId": "00000000-0000-0000-0000-000000000000",
  "anonymousCandidateCode": "ANON-XXXXXXXXXXXXXXXX",
  "education": "BSc Computer Science",
  "yearsOfExperience": 5,
  "professionalSummary": "Backend engineer focused on .NET.",
  "evaluationStatus": "Pending",
  "createdAt": "2026-12-03T21:53:41Z",
  "skills": [{ "name": "C#", "proficiencyLevel": "Advanced" }],
  "certifications": [{ "name": "AZ-204", "issuer": "Microsoft" }],
  "languages": [{ "language": "English", "proficiencyLevel": "Fluent" }]
}
```

### GET /api/blind-profiles/{applicationId}

Returns `200` with `BlindProfileDto` or `404`.

### GET /api/blind-profiles

| Query parameter | Type | Default | Notes |
| --- | --- | --- | --- |
| `page` | int | 1 | Coerced to 1 when below 1. |
| `pageSize` | int | 20 | Coerced to 20 when below 1; capped at 100. |
| `status` | `EvaluationStatus` | null | Optional filter. |

Returns `PagedResult<BlindProfileDto>`.

### POST /api/blind-profiles/{applicationId}/evaluations

Submits a competency-based evaluation. The evaluator id is taken from the JWT, never from the body.

Request:

```json
{
  "technicalScore": 8.5,
  "experienceScore": 7.0,
  "problemSolvingScore": 9.0,
  "communicationScore": 8.0,
  "feedback": "Strong API design skills."
}
```

| Status | Body | Notes |
| --- | --- | --- |
| 201 | `CandidateEvaluationDto` | Evaluation created. |
| 400 | ProblemDetails | A score is outside 0–10, or feedback exceeds 2,000 characters. |
| 404 | ProblemDetails | Unknown application. |

`overallScore` is the average of the four scores rounded to two decimals away from zero. The route requires a valid `applicationId`; the API does not verify that a blind profile already exists before accepting an evaluation.

## Selection pipeline endpoints

Allowed transitions:

```text
Applied -> Screening -> Interview -> Assessment -> FinalReview -> Hired
   |           |            |             |              |
   +-----------+------------+-------------+--------------+--> Rejected
```

Skipped, backward, and same-stage transitions are rejected. Rejection requires a non-empty reason. `Hired` and `Rejected` are terminal.

### POST /api/applications/{applicationId}/stage

Request:

```json
{
  "newStage": "Screening",
  "reason": null,
  "notes": "Resume passed blind review."
}
```

| Status | Body | Notes |
| --- | --- | --- |
| 201 | `PipelineEventDto` | Transition recorded; `Location` points to the history route. |
| 400 | ProblemDetails | Invalid transition, missing rejection reason, invalid enum, or overlong reason/notes. |
| 404 | ProblemDetails | Unknown application. |

`PipelineEventDto`:

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "applicationId": "00000000-0000-0000-0000-000000000000",
  "previousStage": "Applied",
  "newStage": "Screening",
  "changedBy": "00000000-0000-0000-0000-000000000000",
  "reason": null,
  "notes": "Resume passed blind review.",
  "createdAt": "2026-12-03T21:53:41Z"
}
```

### GET /api/applications/{applicationId}/history

Returns `200` with an array of `PipelineEventDto` ordered by creation time. An unknown application returns an empty array, not `404`.

### GET /api/pipeline

| Query parameter | Type | Default | Notes |
| --- | --- | --- | --- |
| `page` | int | 1 | Coerced to 1 when below 1. |
| `pageSize` | int | 20 | Coerced to 20 when below 1; capped at 100. |
| `stage` | `ApplicationStage` | null | Optional stage filter. |
| `status` | `ApplicationStatus` | null | Optional status filter. |
| `jobId` | guid | null | Optional job filter. |

Returns `PagedResult<ApplicationSummaryDto>`:

```json
{
  "items": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "jobId": "00000000-0000-0000-0000-000000000000",
      "currentStage": "Screening",
      "status": "Active",
      "appliedAt": "2026-12-03T21:53:41Z",
      "updatedAt": "2026-12-03T21:53:41Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

### GET /api/pipeline/metrics

Returns aggregate counts and conversion rates across all applications.

```json
{
  "totalApplications": 10,
  "activeApplications": 7,
  "hiredApplications": 1,
  "rejectedApplications": 2,
  "applicationsByStage": {
    "Applied": 3,
    "Screening": 2,
    "Interview": 1,
    "Assessment": 1,
    "FinalReview": 0,
    "Hired": 1,
    "Rejected": 2
  },
  "stageConversionRates": {
    "Applied->Screening": 66.67,
    "Screening->Interview": 50.0,
    "Interview->Assessment": 100.0,
    "Assessment->FinalReview": 0.0,
    "FinalReview->Hired": 0.0
  }
}
```

Conversion rates are `current stage count / previous stage count * 100`, rounded to two decimals away from zero.

## Diversity analytics endpoints

All diversity endpoints require the `DiversityAnalytics` policy (`HRManager`, `Auditor`, `Admin`).

Rules:

- Only surveys with `ConsentRecorded = true` are used.
- Data is aggregated by stage and by `Gender`, `RaceOrEthnicity`, and `DisabilityStatus`.
- Results are suppressed unless the stage has at least five consenting candidates and the group has at least five candidates.
- Metric keys use `Stage:Dimension:Group`, for example `Applied:Gender:Female`.
- Percentages use the stage's consenting candidates as the denominator.
- Empty or whitespace survey values become `Not informed`.
- No individual survey response is ever returned.

### GET /api/jobs/{jobId}/diversity/funnel

Returns `DiversityFunnelReportDto` or `404` if the job does not exist.

```json
{
  "jobId": "00000000-0000-0000-0000-000000000000",
  "totalApplications": 20,
  "candidatesByStage": {
    "Applied": 20,
    "Screening": 12,
    "Interview": 6,
    "Assessment": 3,
    "FinalReview": 1,
    "Hired": 1,
    "Rejected": 4
  },
  "stageConversionRates": {
    "Applied->Screening": 60.0,
    "Screening->Interview": 50.0,
    "Interview->Assessment": 50.0,
    "Assessment->FinalReview": 33.33,
    "FinalReview->Hired": 100.0
  },
  "diversityMetrics": {
    "Applied:Gender:Female": 55.0,
    "Applied:Gender:Male": 45.0
  },
  "smallGroupsSuppressed": true,
  "minimumGroupSize": 5,
  "disclaimer": "Funnel indicators are aggregated. Suppressed groups are omitted and no individual survey responses are exposed."
}
```

### GET /api/jobs/{jobId}/diversity/comparison

Returns `DiversityComparisonDto` or `404`. The `metrics` object uses the same keys as the funnel report.

```json
{
  "jobId": "00000000-0000-0000-0000-000000000000",
  "metrics": {},
  "smallGroupsSuppressed": true,
  "minimumGroupSize": 5,
  "disclaimer": "Aggregated indicators are shown only for groups with at least five consenting candidates. Statistical differences do not by themselves prove discrimination."
}
```

### GET /api/diversity/report

| Query parameter | Type | Required | Default | Notes |
| --- | --- | --- | --- | --- |
| `jobId` | guid | yes | none | A missing or empty value returns `400`. |
| `page` | int | no | 1 | Coerced to 1 when below 1. |
| `pageSize` | int | no | 20 | Coerced to 20 when below 1; capped at 100. |
| `stage` | `ApplicationStage` | no | null | Optional stage filter. |

Returns `PagedResult<DiversityMetricEntryDto>` or `404` when the job does not exist.

```json
{
  "items": [
    {
      "stage": "Applied",
      "dimension": "Gender",
      "group": "Female",
      "percentage": 55.0
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

## Fairness audit endpoints

Fairness findings are heuristic review prompts, not statistical tests or legal conclusions.

### POST /api/jobs/{jobId}/criteria

Creates a weighted criterion. Active criteria weights cannot exceed 100; they do not have to equal 100 at creation. The audit reports when the active total is not exactly 100.

Request:

```json
{
  "name": "Technical depth",
  "weight": 40,
  "description": "API design, C#, .NET, and SQL Server.",
  "isActive": true
}
```

| Status | Body | Notes |
| --- | --- | --- |
| 201 | `SelectionCriterionDto` | Created; `Location` points to the criteria list. |
| 400 | ProblemDetails | Empty name, weight not in `(0, 100]`, or description over 1,000 characters. |
| 404 | ProblemDetails | Unknown job. |
| 409 | ProblemDetails | Duplicate criterion name for this job, or active total would exceed 100. |

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "jobId": "00000000-0000-0000-0000-000000000000",
  "name": "Technical depth",
  "description": "API design, C#, .NET, and SQL Server.",
  "weight": 40,
  "isActive": true,
  "createdAt": "2026-12-03T21:53:41Z",
  "updatedAt": null
}
```

### GET /api/jobs/{jobId}/criteria

Returns `200` with an array of `SelectionCriterionDto`, or `404` if the job does not exist. This is the only way to read job criteria; there is no endpoint that lists jobs.

### PUT /api/jobs/{jobId}/criteria/{criterionId}

Request has the same shape as creation. Returns `200` with the updated criterion, `400` for validation failures, `404` for an unknown job or criterion (or a criterion that belongs to a different job), and `409` for duplicate names or an active total above 100.

There is no delete endpoint for criteria.

### POST /api/jobs/{jobId}/fairness-audit

Runs heuristic checks and returns an array of finding strings.

```json
[
  "Active selection criteria weights total 90%; they must total 100% before finalizing.",
  "Only one active selection criterion is configured; use multiple criteria to reduce single-signal bias.",
  "Some active criteria have no description; descriptions improve consistency of evaluation."
]
```

Returns `404` when the job does not exist. When no criteria are configured, the response contains `"No selection criteria are configured for this job."`.

Checks include: active weight total different from 100, fewer than two active criteria, duplicate names, and missing descriptions.

### GET /api/jobs/{jobId}/disparities

Returns `DisparityIndicatorsDto`:

```json
{
  "jobId": "00000000-0000-0000-0000-000000000000",
  "indicators": ["No selection criteria are configured for this job."],
  "disclaimer": "Indicators are heuristic review prompts only. They are not legal conclusions and must not be used to make automated hiring decisions."
}
```

Returns `404` when the job does not exist.

### GET /api/audit-logs

| Query parameter | Type | Default | Notes |
| --- | --- | --- | --- |
| `page` | int | 1 | Coerced to 1 when below 1. |
| `pageSize` | int | 20 | Coerced to 20 when below 1; capped at 100. |
| `actorId` | guid | null | Optional actor filter. |
| `action` | string | null | Optional exact action filter. |
| `entityType` | string | null | Optional exact entity-type filter. |
| `from` | datetime | null | Optional inclusive lower bound. |
| `to` | datetime | null | Optional inclusive upper bound; must not be before `from`. |

Returns `PagedResult<AuditLogDto>`:

```json
{
  "items": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "actorId": "00000000-0000-0000-0000-000000000000",
      "action": "ApplicationStageAdvanced",
      "entityType": "Application",
      "entityId": "00000000-0000-0000-0000-000000000000",
      "timestamp": "2026-12-03T21:53:41Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

## Security headers

Every response receives:

```text
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Referrer-Policy: no-referrer
Permissions-Policy: camera=(), microphone=(), geolocation=()
```

Responses under `/api/auth` and `/api/users` also receive:

```text
Cache-Control: no-store
Pragma: no-cache
```

## Implementation gaps

The following are not exposed by this API and cannot be discovered or created through HTTP:

- Jobs: there are no job create/read/list/update endpoints. Job ids must be obtained from the database.
- Candidates and candidate profiles: there are no create/read endpoints.
- Applications: there are no create/read endpoints, although applications can be listed through `/api/pipeline` and advanced through the stage endpoint once they exist.
- Criteria deletion.
- Aggregate diversity across all jobs in one request; the report requires a `jobId`.

See [DEMO.md](DEMO.md) for a SQL bootstrap that supplies the missing job/candidate/application rows for a local demonstration.
