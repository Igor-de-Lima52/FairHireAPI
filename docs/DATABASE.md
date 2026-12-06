# Database and Persistence

FairHire uses Entity Framework Core 8 with SQL Server. Persistence lives in `FairHire.Infrastructure`; the API never accesses `FairHireDbContext` directly.

## Connection and provider

- Provider: `Microsoft.EntityFrameworkCore.SqlServer` 8.0.34.
- Connection string key: `ConnectionStrings:DefaultConnection`.
- The committed value targets LocalDB and contains no credential:

```text
Server=(localdb)\MSSQLLocalDB;Database=FairHireDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

- `EnableRetryOnFailure`: 5 retries, maximum 10-second delay.
- Command timeout: 60 seconds.
- Migrations assembly: `FairHire.Infrastructure`.

## Schemas

| Schema | Purpose |
| --- | --- |
| `dbo` | Core recruitment domain (jobs, candidates, applications, blind screening, criteria, pipeline, evaluations). |
| `privacy` | Voluntary demographic surveys, isolated from recruiter-facing data. |
| `audit` | Append-only traceability records. |
| `identity` | ASP.NET Core Identity tables and refresh tokens. |

`modelBuilder.HasDefaultSchema("dbo")` applies to the core tables. Identity tables are explicitly mapped to `identity`.

## Entity relationship overview

```mermaid
erDiagram
    Candidate ||--o| CandidateProfile : has
    CandidateProfile ||--o{ CandidateSkill : contains
    CandidateProfile ||--o{ CandidateCertification : contains
    CandidateProfile ||--o{ CandidateLanguage : contains
    Candidate ||--o{ Application : submits
    Job ||--o{ Application : receives
    Job ||--o{ JobSelectionCriterion : defines
    Application ||--o| BlindProfile : anonymizes
    BlindProfile ||--o{ BlindProfileSkill : contains
    BlindProfile ||--o{ BlindProfileCertification : contains
    BlindProfile ||--o{ BlindProfileLanguage : contains
    Application ||--o{ PipelineEvent : records
    Application ||--o{ CandidateEvaluation : receives
    Candidate ||--o| DiversitySurvey : answers
    ApplicationUser ||--o{ RefreshToken : owns
```

All `Guid` primary keys are generated in the domain and configured with `ValueGeneratedNever`.

## dbo tables

### Jobs

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `Title` | `nvarchar(200)` | required |
| `Description` | `nvarchar(4000)` | required |
| `Department` | `nvarchar(200)` | required |
| `Location` | `nvarchar(200)` | required |
| `Status` | `nvarchar(20)` | required, string enum, `CK_Jobs_Status` |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Indexes: `IX_Jobs_Status`, `IX_Jobs_Status_CreatedAt`.

Check constraint: `Status IN ('Draft', 'Open', 'Paused', 'Closed', 'Archived')`.

### Candidates

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `FullName` | `nvarchar(200)` | required |
| `Email` | `nvarchar(320)` | required |
| `Phone` | `nvarchar(30)` | nullable |
| `CPF` | `nvarchar(14)` | nullable |
| `Address` | `nvarchar(500)` | nullable |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |
| `NormalizedEmail` | `nvarchar(320)` | computed, stored, required |
| `NormalizedCpf` | `nvarchar(14)` | computed, stored, nullable |

Computed columns:

```sql
NormalizedEmail = UPPER(LTRIM(RTRIM([Email])))
NormalizedCpf   = REPLACE(REPLACE(REPLACE([CPF], '.', ''), '-', ''), ' ', '')
```

Indexes:

- `UX_Candidates_NormalizedEmail` unique on `NormalizedEmail`.
- `UX_Candidates_NormalizedCpf` unique on `NormalizedCpf` with filter `[CPF] IS NOT NULL`.
- `IX_Candidates_CreatedAt`.

These indexes enforce case-insensitive email uniqueness and CPF uniqueness when a CPF is present.

### CandidateProfiles

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateId` | `uniqueidentifier` | FK -> `Candidates.Id`, required, unique |
| `Education` | `nvarchar(200)` | nullable |
| `YearsOfExperience` | `int` | required, `>= 0` |
| `ProfessionalSummary` | `nvarchar(4000)` | nullable |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Index: `UX_CandidateProfiles_CandidateId` unique.

Check constraint: `YearsOfExperience >= 0`.

Relationship: one-to-one with `Candidates`; `ON DELETE CASCADE`.

### CandidateSkills

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateProfileId` | `uniqueidentifier` | FK -> `CandidateProfiles.Id`, required |
| `Name` | `nvarchar(200)` | required |
| `ProficiencyLevel` | `nvarchar(50)` | nullable |

Index: `IX_CandidateSkills_CandidateProfileId`. Cascade delete from `CandidateProfiles`.

### CandidateCertifications

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateProfileId` | `uniqueidentifier` | FK -> `CandidateProfiles.Id`, required |
| `Name` | `nvarchar(200)` | required |
| `Issuer` | `nvarchar(200)` | nullable |
| `IssuedAt` | `datetime2` | nullable |
| `ExpiresAt` | `datetime2` | nullable |

Index: `IX_CandidateCertifications_CandidateProfileId`. Cascade delete from `CandidateProfiles`.

Check constraint: `ExpiresAt IS NULL OR IssuedAt IS NULL OR ExpiresAt >= IssuedAt`.

### CandidateLanguages

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateProfileId` | `uniqueidentifier` | FK -> `CandidateProfiles.Id`, required |
| `Language` | `nvarchar(100)` | required |
| `ProficiencyLevel` | `nvarchar(50)` | nullable |

Index: `IX_CandidateLanguages_CandidateProfileId`. Cascade delete from `CandidateProfiles`.

### Applications

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateId` | `uniqueidentifier` | FK -> `Candidates.Id`, required, restrict |
| `JobId` | `uniqueidentifier` | FK -> `Jobs.Id`, required, restrict |
| `CurrentStage` | `nvarchar(20)` | required, string enum |
| `Status` | `nvarchar(20)` | required, string enum |
| `AppliedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Indexes: `IX_Applications_JobId`, `IX_Applications_CandidateId`, `IX_Applications_Status`, `IX_Applications_CurrentStage`, `IX_Applications_AppliedAt`, `IX_Applications_CandidateId_JobId`.

Check constraints:

- `CurrentStage IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')`
- `Status IN ('Active', 'Hired', 'Rejected', 'Withdrawn')`

Relationships:

- `Candidate` and `Job` use `ON DELETE RESTRICT`.
- `PipelineEvents` and `CandidateEvaluations` use `ON DELETE RESTRICT` to preserve history.

### BlindProfiles

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `ApplicationId` | `uniqueidentifier` | FK -> `Applications.Id`, required, unique |
| `AnonymousCandidateCode` | `nvarchar(50)` | required, unique |
| `Education` | `nvarchar(200)` | nullable |
| `YearsOfExperience` | `int` | required, `>= 0` |
| `ProfessionalSummary` | `nvarchar(4000)` | nullable |
| `EvaluationStatus` | `nvarchar(20)` | required, string enum |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Indexes:

- `UX_BlindProfiles_ApplicationId` unique.
- `UX_BlindProfiles_AnonymousCandidateCode` unique.
- `IX_BlindProfiles_EvaluationStatus`.

Check constraints:

- `EvaluationStatus IN ('Pending', 'InProgress', 'Completed')`
- `YearsOfExperience >= 0`

Relationship: one-to-one with `Applications`; `ON DELETE RESTRICT`.

The table intentionally contains no name, email, phone, CPF, address, birth date, gender, race/ethnicity, or disability columns.

### BlindProfileSkills

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `BlindProfileId` | `uniqueidentifier` | FK -> `BlindProfiles.Id`, required |
| `Name` | `nvarchar(200)` | required |
| `ProficiencyLevel` | `nvarchar(50)` | nullable |

Index: `IX_BlindProfileSkills_BlindProfileId`. Cascade delete from `BlindProfiles`.

### BlindProfileCertifications

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `BlindProfileId` | `uniqueidentifier` | FK -> `BlindProfiles.Id`, required |
| `Name` | `nvarchar(200)` | required |
| `Issuer` | `nvarchar(200)` | nullable |

Index: `IX_BlindProfileCertifications_BlindProfileId`. Cascade delete from `BlindProfiles`.

### BlindProfileLanguages

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `BlindProfileId` | `uniqueidentifier` | FK -> `BlindProfiles.Id`, required |
| `Language` | `nvarchar(100)` | required |
| `ProficiencyLevel` | `nvarchar(50)` | nullable |

Index: `IX_BlindProfileLanguages_BlindProfileId`. Cascade delete from `BlindProfiles`.

### PipelineEvents

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `ApplicationId` | `uniqueidentifier` | FK -> `Applications.Id`, required, restrict |
| `PreviousStage` | `nvarchar(20)` | nullable, string enum |
| `NewStage` | `nvarchar(20)` | required, string enum |
| `ChangedBy` | `uniqueidentifier` | required |
| `Reason` | `nvarchar(500)` | nullable |
| `Notes` | `nvarchar(2000)` | nullable |
| `CreatedAt` | `datetime2` | required |

Indexes: `IX_PipelineEvents_ApplicationId_CreatedAt`, `IX_PipelineEvents_NewStage`.

Check constraints:

- `PreviousStage IS NULL OR PreviousStage IN (all seven stages)`
- `NewStage IN (all seven stages)`
- `PreviousStage IS NULL OR PreviousStage <> NewStage`

The application layer appends events; there is no update or delete path.

### CandidateEvaluations

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `ApplicationId` | `uniqueidentifier` | FK -> `Applications.Id`, required, restrict |
| `EvaluatorId` | `uniqueidentifier` | required |
| `TechnicalScore` | `decimal(5,2)` | required, 0–10 |
| `ExperienceScore` | `decimal(5,2)` | required, 0–10 |
| `ProblemSolvingScore` | `decimal(5,2)` | required, 0–10 |
| `CommunicationScore` | `decimal(5,2)` | required, 0–10 |
| `OverallScore` | `decimal(5,2)` | required, 0–10 |
| `Feedback` | `nvarchar(4000)` | nullable |
| `CreatedAt` | `datetime2` | required |

Indexes: `IX_CandidateEvaluations_ApplicationId_EvaluatorId`, `IX_CandidateEvaluations_EvaluatorId`.

Check constraint `CK_CandidateEvaluations_Scores` verifies all five scores are between 0 and 10.

### JobSelectionCriteria

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `JobId` | `uniqueidentifier` | FK -> `Jobs.Id`, required |
| `Name` | `nvarchar(200)` | required |
| `Description` | `nvarchar(2000)` | nullable |
| `Weight` | `decimal(5,2)` | required, `> 0` and `<= 100` |
| `IsActive` | `bit` | required |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Index: `IX_JobSelectionCriteria_JobId_IsActive`.

Check constraint: `Weight > 0 AND Weight <= 100`.

Relationship: cascade delete from `Jobs`. Duplicate names are prevented by the application service, not by a database index. Active criteria must not exceed 100 total in the service; equality with 100 is checked by the fairness audit.

## privacy schema

### DiversitySurveys

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `CandidateId` | `uniqueidentifier` | FK -> `Candidates.Id`, required, unique |
| `Gender` | `nvarchar(100)` | nullable |
| `RaceOrEthnicity` | `nvarchar(100)` | nullable |
| `DisabilityStatus` | `nvarchar(100)` | nullable |
| `ConsentRecorded` | `bit` | required |
| `ConsentTimestamp` | `datetime2` | nullable |
| `CreatedAt` | `datetime2` | required |
| `UpdatedAt` | `datetime2` | nullable |

Indexes: `UX_DiversitySurveys_CandidateId` unique, `IX_DiversitySurveys_ConsentRecorded`.

Check constraint `CK_DiversitySurveys_Consent`:

```sql
([ConsentRecorded] = 1 AND [ConsentTimestamp] IS NOT NULL)
OR ([ConsentRecorded] = 0 AND [ConsentTimestamp] IS NULL)
```

Relationship: one-to-one with `Candidates`; cascade delete.

This schema is isolated so recruiter-facing queries can avoid joining sensitive demographic data.

## audit schema

### AuditLogs

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `ActorId` | `uniqueidentifier` | required |
| `Action` | `nvarchar(200)` | required |
| `EntityType` | `nvarchar(200)` | required |
| `EntityId` | `uniqueidentifier` | required |
| `Timestamp` | `datetime2` | required |
| `Details` | `nvarchar(4000)` | nullable |

Indexes: `IX_AuditLogs_EntityType_EntityId_Timestamp`, `IX_AuditLogs_ActorId`, `IX_AuditLogs_Timestamp`.

Audit entries are append-only. The API exposes a read-only paginated query with actor, action, entity type, and time-range filters.

## identity schema

ASP.NET Core Identity uses `Guid` keys and the following tables:

| Table | Purpose |
| --- | --- |
| `Users` | `ApplicationUser` (adds `DisplayName`, `IsActive`, `CreatedAtUtc`, `LastLoginAtUtc`, `DeactivatedAtUtc`) |
| `Roles` | `ApplicationRole` |
| `UserRoles` | User-to-role assignments |
| `UserClaims` | User claims |
| `UserLogins` | External logins (no external provider is configured) |
| `UserTokens` | Identity tokens |
| `RoleClaims` | Role claims |
| `RefreshTokens` | Hashed refresh tokens with rotation metadata |

`Users` custom columns:

| Column | Type | Constraints |
| --- | --- | --- |
| `DisplayName` | `nvarchar(200)` | required |
| `IsActive` | `bit` | required, indexed |
| `CreatedAtUtc` | `datetime2` | required |
| `LastLoginAtUtc` | `datetime2` | nullable |
| `DeactivatedAtUtc` | `datetime2` | nullable |

Identity also enforces a unique email (`RequireUniqueEmail = true`).

### RefreshTokens

| Column | Type | Constraints |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | PK |
| `UserId` | `uniqueidentifier` | FK -> `identity.Users.Id`, required, cascade |
| `TokenHash` | `nvarchar(128)` | required, unique (SHA-256 hex) |
| `FamilyId` | `uniqueidentifier` | required |
| `CreatedAtUtc` | `datetime2` | required |
| `ExpiresAtUtc` | `datetime2` | required |
| `RevokedAtUtc` | `datetime2` | nullable |
| `RevokedReason` | `nvarchar(200)` | nullable |
| `ReplacedByTokenId` | `uniqueidentifier` | nullable |

Indexes: unique `IX_RefreshTokens_TokenHash`, `IX_RefreshTokens_UserId`, `IX_RefreshTokens_FamilyId`, `IX_RefreshTokens_ExpiresAtUtc`.

Raw refresh tokens are never stored. The store generates 64 random bytes, Base64URL-encodes them, and persists only the uppercase SHA-256 hex hash.

## Migrations

Two migrations are committed under `FairHire.Infrastructure/Data/Migrations`:

1. `20261203012924_InitialCreate` — creates the `dbo`, `privacy`, and `audit` schemas, 16 domain tables, indexes, and check constraints.
2. `20261203215341_AddIdentityAndRefreshTokens` — creates the `identity` schema, Identity tables, `RefreshTokens`, and the custom `Users` columns.

The model snapshot is `FairHireDbContextModelSnapshot.cs`. Startup does not call `EnsureCreated` and does not use `HasData`; schema changes are applied with migrations.

## Creating and applying migrations

From the repository root:

```powershell
dotnet tool restore

dotnet ef migrations add <MigrationName> `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure `
  --output-dir Data/Migrations

dotnet ef database update `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure
```

`FairHire.Infrastructure` contains a design-time factory (`FairHireDbContextFactory`), so `--startup-project FairHire.Infrastructure` works even when the API host is blocked from loading.

Verify model/migration consistency and generate an idempotent script:

```powershell
dotnet ef migrations has-pending-model-changes `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure

dotnet ef migrations script --idempotent `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure `
  --output migrations.sql
```

## Seeding

Seeding is disabled by default. It runs only when `ASPNETCORE_ENVIRONMENT=Development` and `Database:SeedOnStartup=true`.

On startup:

1. `Database.MigrateAsync()` applies pending migrations.
2. `IdentitySeeder.SeedAsync` ensures the four roles exist and creates a development Admin when all three `Identity:DevelopmentAdmin:*` values are configured.
3. `DatabaseSeeder.SeedAsync` upserts by natural key:
   - Two jobs and six weighted criteria:
     - `Backend Engineer` (`Open`): Technical depth 40, Problem solving 30, Communication 30.
     - `Data Analyst` (`Draft`): SQL and data modeling 40, Statistical reasoning 35, Privacy awareness 25.
   - Seven demo candidates (`demo.candidate@example.test`, `demo.candidate2@example.test`, ...).
   - Seven applications for `Backend Engineer`, one per pipeline stage: `Applied`, `Screening`, `Interview`, `Assessment`, `FinalReview`, `Hired`, `Rejected`.

The seed is idempotent: jobs are matched by title, criteria by job and name, candidates by e-mail, candidate profiles by candidate, and applications by candidate and job. Re-running it does not duplicate rows and backfills any missing seeded data. It inserts candidate profiles with skills, certifications, and languages, but not blind profiles, evaluations, or diversity surveys. See [DEMO.md](DEMO.md) for the remaining demo bootstrap.

## Delete behavior summary

| Relationship | Behavior |
| --- | --- |
| Candidate -> CandidateProfile | Cascade |
| CandidateProfile -> skills/certifications/languages | Cascade |
| Candidate -> DiversitySurvey | Cascade |
| Job -> JobSelectionCriterion | Cascade |
| BlindProfile -> skills/certifications/languages | Cascade |
| Application -> BlindProfile | Restrict |
| Application -> PipelineEvents / CandidateEvaluations | Restrict |
| Application -> Candidate / Job | Restrict |
| RefreshToken -> User | Cascade |

Because application history and evaluations use `RESTRICT`, deleting a candidate or job that has applications will fail at the database level. The application layer exposes no delete operations for these records.
