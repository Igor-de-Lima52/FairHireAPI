# End-to-End Demo

This walkthrough exercises authentication, blind screening, evaluation, pipeline movement, fairness criteria, diversity analytics, and audit logs against a local SQL Server database.

The seeded database contains two jobs, six criteria, seven candidates, seven candidate profiles, and seven applications across the pipeline stages, but no blind profiles, evaluations, or diversity surveys. There is no HTTP endpoint to create profiles or surveys, so this demo creates blind profiles through the API and optionally adds ten more candidates with SQL for diversity reporting.

## What you need

- SQL Server LocalDB (or adjust the connection string).
- The API configured with a JWT key and a development Admin.
- PowerShell 5.1+.
- The `SqlServer` PowerShell module for `Invoke-Sqlcmd`, or `sqlcmd`/SSMS to run the SQL block manually.

## 1. Configure local secrets

From the repository root:

```powershell
dotnet user-secrets set "Jwt:SecretKey" "dev-only-fairhire-jwt-signing-key-at-least-32-bytes" --project FairHire.API
dotnet user-secrets set "Identity:DevelopmentAdmin:Email" "demo.admin@example.test" --project FairHire.API
dotnet user-secrets set "Identity:DevelopmentAdmin:Password" "FairHire!Demo2026" --project FairHire.API
dotnet user-secrets set "Identity:DevelopmentAdmin:DisplayName" "Demo Administrator" --project FairHire.API
```

These are development-only values. Never reuse them outside a local environment.

## 2. Apply migrations, seed, and start the API

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Database__SeedOnStartup = "true"
dotnet run --project FairHire.API --launch-profile https
```

On startup the API applies migrations, creates the four roles and the demo Admin, and inserts the two sample jobs, six criteria, seven candidates, seven candidate profiles, and seven applications. Leave the API running.

Swagger UI: `https://localhost:7078/swagger`

The seeding is idempotent. On later runs it will not duplicate jobs or criteria.

## 3. Add optional diversity surveys

Candidate profiles are already seeded for all demo candidates. Save the following as `$env:TEMP\fairhire-demo-data.sql` and run it against `FairHireDb` to add the optional diversity candidates and surveys. The script also backfills the main candidate profile if it is missing, and it is safe to run more than once.

```sql
DECLARE @JobId uniqueidentifier;
DECLARE @MainCandidateId uniqueidentifier;
DECLARE @MainProfileId uniqueidentifier;
DECLARE @MainApplicationId uniqueidentifier;
DECLARE @LoopIndex int;
DECLARE @LoopEmail nvarchar(320);
DECLARE @LoopGender nvarchar(100);
DECLARE @LoopCandidateId uniqueidentifier;
DECLARE @LoopApplicationId uniqueidentifier;

SELECT TOP (1) @JobId = Id
FROM dbo.Jobs
WHERE Title = N'Backend Engineer'
ORDER BY CreatedAt;

IF @JobId IS NULL
    THROW 50000, N'Backend Engineer job not found. Start the API with Database:SeedOnStartup=true first.', 1;

SELECT @MainCandidateId = Id
FROM dbo.Candidates
WHERE Email = N'demo.candidate@example.test';

IF @MainCandidateId IS NULL
BEGIN
    SET @MainCandidateId = NEWID();

    INSERT INTO dbo.Candidates (Id, FullName, Email, Phone, CPF, Address, CreatedAt)
    VALUES (
        @MainCandidateId,
        N'Demo Candidate',
        N'demo.candidate@example.test',
        N'(11) 98765-4321',
        N'000.000.001-91',
        N'Sao Paulo, SP',
        SYSUTCDATETIME());
END;

SELECT @MainProfileId = Id
FROM dbo.CandidateProfiles
WHERE CandidateId = @MainCandidateId;

IF @MainProfileId IS NULL
BEGIN
    SET @MainProfileId = NEWID();

    INSERT INTO dbo.CandidateProfiles
        (Id, CandidateId, Education, YearsOfExperience, ProfessionalSummary, CreatedAt)
    VALUES (
        @MainProfileId,
        @MainCandidateId,
        N'BSc Computer Science, Demo Candidate',
        7,
        N'Demo Candidate is a backend engineer. Reach me at demo.candidate@example.test or (11) 98765-4321. CPF 000.000.001-91.',
        SYSUTCDATETIME());

    INSERT INTO dbo.CandidateSkills (Id, CandidateProfileId, Name, ProficiencyLevel)
    VALUES
        (NEWID(), @MainProfileId, N'C#', N'Advanced'),
        (NEWID(), @MainProfileId, N'SQL Server', N'Advanced'),
        (NEWID(), @MainProfileId, N'ASP.NET Core', N'Intermediate');

    INSERT INTO dbo.CandidateCertifications (Id, CandidateProfileId, Name, Issuer, IssuedAt, ExpiresAt)
    VALUES (NEWID(), @MainProfileId, N'Azure Fundamentals', N'Microsoft', NULL, NULL);

    INSERT INTO dbo.CandidateLanguages (Id, CandidateProfileId, Language, ProficiencyLevel)
    VALUES
        (NEWID(), @MainProfileId, N'Portuguese', N'Native'),
        (NEWID(), @MainProfileId, N'English', N'Advanced');
END;

SELECT @MainApplicationId = Id
FROM dbo.Applications
WHERE CandidateId = @MainCandidateId AND JobId = @JobId;

IF @MainApplicationId IS NULL
BEGIN
    SET @MainApplicationId = NEWID();

    INSERT INTO dbo.Applications
        (Id, CandidateId, JobId, CurrentStage, Status, AppliedAt)
    VALUES (
        @MainApplicationId,
        @MainCandidateId,
        @JobId,
        N'Applied',
        N'Active',
        SYSUTCDATETIME());
END;

SELECT @JobId AS JobId,
       @MainCandidateId AS CandidateId,
       @MainApplicationId AS ApplicationId;

SET @LoopIndex = 1;

WHILE @LoopIndex <= 10
BEGIN
    SET @LoopEmail = CONCAT(N'demo.div', @LoopIndex, N'@example.test');
    SET @LoopGender = CASE WHEN @LoopIndex <= 5 THEN N'Female' ELSE N'Male' END;
    SET @LoopCandidateId = NULL;
    SET @LoopApplicationId = NULL;

    SELECT @LoopCandidateId = Id
    FROM dbo.Candidates
    WHERE Email = @LoopEmail;

    IF @LoopCandidateId IS NULL
    BEGIN
        SET @LoopCandidateId = NEWID();

        INSERT INTO dbo.Candidates (Id, FullName, Email, CreatedAt)
        VALUES (
            @LoopCandidateId,
            CONCAT(N'Demo Diversity ', @LoopIndex),
            @LoopEmail,
            SYSUTCDATETIME());
    END;

    SELECT @LoopApplicationId = Id
    FROM dbo.Applications
    WHERE CandidateId = @LoopCandidateId AND JobId = @JobId;

    IF @LoopApplicationId IS NULL
    BEGIN
        SET @LoopApplicationId = NEWID();

        INSERT INTO dbo.Applications
            (Id, CandidateId, JobId, CurrentStage, Status, AppliedAt)
        VALUES (
            @LoopApplicationId,
            @LoopCandidateId,
            @JobId,
            N'Screening',
            N'Active',
            SYSUTCDATETIME());
    END;

    IF NOT EXISTS (SELECT 1 FROM privacy.DiversitySurveys WHERE CandidateId = @LoopCandidateId)
    BEGIN
        INSERT INTO privacy.DiversitySurveys
            (Id, CandidateId, Gender, RaceOrEthnicity, DisabilityStatus, ConsentRecorded, ConsentTimestamp, CreatedAt)
        VALUES (
            NEWID(),
            @LoopCandidateId,
            @LoopGender,
            N'White',
            N'No',
            1,
            SYSUTCDATETIME(),
            SYSUTCDATETIME());
    END;

    SET @LoopIndex = @LoopIndex + 1;
END;
```

Run it:

```powershell
Invoke-Sqlcmd `
  -ServerInstance "(localdb)\MSSQLLocalDB" `
  -Database FairHireDb `
  -InputFile "$env:TEMP\fairhire-demo-data.sql"
```

With `sqlcmd` instead:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d FairHireDb -E -i "$env:TEMP\fairhire-demo-data.sql"
```

The optional block creates ten consenting candidates at the `Screening` stage: five `Female`, five `Male`, all `White` and `No` for disability. That makes each gender group exactly 5 and demonstrates the suppression threshold.

## 4. Start a PowerShell demo session

```powershell
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }

$base = "https://localhost:7078"

$login = Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/auth/login" `
  -ContentType "application/json" `
  -Body (@{
      email = "demo.admin@example.test"
      password = "FairHire!Demo2026"
  } | ConvertTo-Json)

$headers = @{ Authorization = "Bearer $($login.accessToken)" }
$login | Select-Object accessTokenExpiresAtUtc, refreshTokenExpiresAtUtc
```

Expected: `200`, two future timestamps, and non-empty tokens. The login response is `accessToken`, `accessTokenExpiresAtUtc`, `refreshToken`, `refreshTokenExpiresAtUtc`.

## 5. Resolve the demo ids

There is no jobs endpoint, so read the ids from SQL:

```powershell
$jobId = (Invoke-Sqlcmd `
  -ServerInstance "(localdb)\MSSQLLocalDB" `
  -Database FairHireDb `
  -Query "SELECT TOP (1) Id FROM dbo.Jobs WHERE Title = N'Backend Engineer' ORDER BY CreatedAt;").Id

$applicationId = (Invoke-Sqlcmd `
  -ServerInstance "(localdb)\MSSQLLocalDB" `
  -Database FairHireDb `
  -Query "SELECT TOP (1) a.Id FROM dbo.Applications a JOIN dbo.Candidates c ON c.Id = a.CandidateId WHERE c.Email = N'demo.candidate@example.test';").Id

$jobId
$applicationId
```

## 6. Confirm identity and authorization

```powershell
Invoke-RestMethod -Method Get -Uri "$base/api/auth/me" -Headers $headers
```

Expected: your Admin id, `demo.admin@example.test`, roles including `Admin`, and `isActive = true`.

A missing token returns `401`. A token with the wrong role returns `403` without leaking data.

## 7. Create and inspect the blind profile

```powershell
$blind = Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/blind-profiles" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body (@{ applicationId = $applicationId } | ConvertTo-Json)

$blind
```

Expected: `201 Created` the first time, `200 OK` on repeat, the same `id` and `anonymousCandidateCode`, skills/certifications/languages copied, and no name, email, phone, CPF, address, gender, race, or disability fields.

Check the sanitization:

```powershell
$blind.education
$blind.professionalSummary
```

The summary should contain `[REDACTED]` where the candidate's name, email, phone, and CPF appeared. The anonymous code should not resemble the candidate's identity.

Fetch it directly:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/blind-profiles/$applicationId" `
  -Headers $headers
```

List profiles with a status filter:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/blind-profiles?page=1&pageSize=20&status=Pending" `
  -Headers $headers
```

## 8. Submit an evaluation

```powershell
$evaluation = Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/blind-profiles/$applicationId/evaluations" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body (@{
      technicalScore = 8.5
      experienceScore = 7.0
      problemSolvingScore = 9.0
      communicationScore = 8.0
      feedback = "Strong API design and clear reasoning."
  } | ConvertTo-Json)

$evaluation
```

Expected: `201 Created`, `overallScore = 8.13` (the mean of 8.5, 7.0, 9.0, and 8.0, rounded away from zero to two decimals).

Invalid scores outside 0–10 return `400` with field errors.

## 9. Move the application through the pipeline

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/applications/$applicationId/stage" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body (@{
      newStage = "Screening"
      reason = $null
      notes = "Advanced during demo."
  } | ConvertTo-Json)
```

Expected: `201 Created` with a `PipelineEventDto` containing `previousStage = "Applied"` and `newStage = "Screening"`.

Read history and the job pipeline:

```powershell
Invoke-RestMethod -Method Get -Uri "$base/api/applications/$applicationId/history" -Headers $headers
Invoke-RestMethod -Method Get -Uri "$base/api/pipeline?page=1&pageSize=20&jobId=$jobId" -Headers $headers
Invoke-RestMethod -Method Get -Uri "$base/api/pipeline/metrics" -Headers $headers
```

Invalid moves fail. For example, `Applied -> Hired` returns `400`. `Rejected` requires a non-empty `reason`; `Hired` and `Rejected` are terminal.

## 10. Inspect criteria and run a fairness audit

```powershell
$criteria = Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/jobs/$jobId/criteria" `
  -Headers $headers

$criteria | Format-Table name, weight, isActive, description

$findings = Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/jobs/$jobId/fairness-audit" `
  -Headers $headers

$findings
```

Expected: the seeded `Backend Engineer` criteria total 100 and all have descriptions, so `$findings` is empty. The audit flags no criteria, no active criteria, a total other than 100, a single active criterion, duplicate names, or active criteria without descriptions.

Demonstrate a finding by temporarily deactivating `Communication`:

```powershell
$communication = $criteria | Where-Object { $_.name -eq "Communication" }

$updated = @{
    name = $communication.name
    weight = $communication.weight
    description = $communication.description
    isActive = $false
} | ConvertTo-Json

Invoke-RestMethod `
  -Method Put `
  -Uri "$base/api/jobs/$jobId/criteria/$($communication.id)" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body $updated

Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/jobs/$jobId/fairness-audit" `
  -Headers $headers
```

Expected: a finding that active criteria total 70% and must total 100%. Restore it:

```powershell
$restored = @{
    name = $communication.name
    weight = $communication.weight
    description = $communication.description
    isActive = $true
} | ConvertTo-Json

Invoke-RestMethod `
  -Method Put `
  -Uri "$base/api/jobs/$jobId/criteria/$($communication.id)" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body $restored
```

Trying to create a tenth active point over the cap is rejected:

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/jobs/$jobId/criteria" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body (@{
      name = "Culture add"
      weight = 10
      description = "Values alignment."
      isActive = $true
  } | ConvertTo-Json)
```

Expected: `400` because active weights would exceed 100. Create it inactive instead if you want to keep it.

Preview disparity indicators:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/jobs/$jobId/disparities" `
  -Headers $headers
```

Expected: the same findings plus a disclaimer. This endpoint is a review prompt, not a statistical or legal conclusion.

## 11. Read diversity analytics

The job funnel:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/jobs/$jobId/diversity/funnel" `
  -Headers $headers
```

Expected with the optional block: ten consenting applications at `Screening`; gender groups of 5 each (50% each), race `White` 100%, disability `No` 100%. Groups below 5 are omitted, not shown as zero.

The comparison:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/jobs/$jobId/diversity/comparison" `
  -Headers $headers
```

The paginated report:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/diversity/report?jobId=$jobId&stage=Screening&page=1&pageSize=50" `
  -Headers $headers
```

`jobId` is required. Omitting it returns `400` with `{"error":"jobId is required."}`.

Funnel conversion rates are based on current stage counts, not a historical cohort. Because the demo has 1 `Applied` and 10 `Screening`, `Applied->Screening` is 1000%. This is expected for this metric definition.

Diversity endpoints require `HRManager`, `Auditor`, or `Admin`. The demo Admin can call them; a `Recruiter` receives `403`.

## 12. Read audit logs

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/audit-logs?page=1&pageSize=20" `
  -Headers $headers
```

Expected: entries for blind profile creation, evaluation submission, application stage advancement, criterion updates, and user operations, with actor ids, actions, entity types, timestamps, and details.

Filtered query:

```powershell
Invoke-RestMethod `
  -Method Get `
  -Uri "$base/api/audit-logs?page=1&pageSize=20&entityType=Application&action=ApplicationStageAdvanced" `
  -Headers $headers
```

Invalid ranges return `400` when `from` is later than `to`. Audit logs are readable only by `Auditor` and `Admin`.

## 13. Refresh, change password, and log out

Refresh:

```powershell
$refreshed = Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/auth/refresh" `
  -ContentType "application/json" `
  -Body (@{ refreshToken = $login.refreshToken } | ConvertTo-Json)

$headers = @{ Authorization = "Bearer $($refreshed.accessToken)" }
$refreshed.refreshTokenExpiresAtUtc
```

The old refresh token is now revoked. Presenting it again returns `401` and revokes the user's active refresh tokens.

Change the password:

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/auth/change-password" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body (@{
      currentPassword = "FairHire!Demo2026"
      newPassword = "FairHire!Demo2026Changed"
  } | ConvertTo-Json)
```

Expected: `204`. All refresh tokens are revoked, so the current refresh token no longer works. The new password must differ from the old one and satisfy the policy.

Log out with a valid refresh token:

```powershell
Invoke-RestMethod `
  -Method Post `
  -Uri "$base/api/auth/logout" `
  -ContentType "application/json" `
  -Body (@{ refreshToken = $refreshed.refreshToken } | ConvertTo-Json)
```

Expected: `204`.

If you changed the demo Admin password, either use the new password in later runs or delete the LocalDB database and start over.

## 14. Cleanup

The API can keep running. Remove demo business data:

```sql
DELETE bp
FROM dbo.BlindProfiles AS bp
JOIN dbo.Applications AS a ON a.Id = bp.ApplicationId
JOIN dbo.Candidates AS c ON c.Id = a.CandidateId
WHERE c.Email = N'demo.candidate@example.test'
   OR c.Email LIKE N'demo.div%@example.test';

DELETE pe
FROM dbo.PipelineEvents AS pe
JOIN dbo.Applications AS a ON a.Id = pe.ApplicationId
JOIN dbo.Candidates AS c ON c.Id = a.CandidateId
WHERE c.Email = N'demo.candidate@example.test'
   OR c.Email LIKE N'demo.div%@example.test';

DELETE ce
FROM dbo.CandidateEvaluations AS ce
JOIN dbo.Applications AS a ON a.Id = ce.ApplicationId
JOIN dbo.Candidates AS c ON c.Id = a.CandidateId
WHERE c.Email = N'demo.candidate@example.test'
   OR c.Email LIKE N'demo.div%@example.test';

DELETE a
FROM dbo.Applications AS a
JOIN dbo.Candidates AS c ON c.Id = a.CandidateId
WHERE c.Email = N'demo.candidate@example.test'
   OR c.Email LIKE N'demo.div%@example.test';

DELETE c
FROM dbo.Candidates AS c
WHERE c.Email = N'demo.candidate@example.test'
   OR c.Email LIKE N'demo.div%@example.test';
```

Candidate profiles, skills, certifications, languages, and diversity surveys cascade from `Candidates`. Blind profile children cascade from `BlindProfiles`.

Audit rows are intentionally not deleted by the cleanup: they are the audit trail. To purge demo orphan references only:

```sql
DELETE al
FROM audit.AuditLogs AS al
WHERE (al.EntityType = N'Application' AND al.EntityId NOT IN (SELECT Id FROM dbo.Applications))
   OR (al.EntityType = N'BlindProfile' AND al.EntityId NOT IN (SELECT Id FROM dbo.BlindProfiles))
   OR (al.EntityType = N'CandidateEvaluation' AND al.EntityId NOT IN (SELECT Id FROM dbo.CandidateEvaluations));
```

To reset everything, stop the API, drop the database, and recreate it:

```powershell
dotnet ef database drop --force `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure

dotnet ef database update `
  --project FairHire.Infrastructure `
  --startup-project FairHire.Infrastructure
```

Then rerun step 2 with `Database__SeedOnStartup=true` to reseed jobs, criteria, roles, and the demo Admin.

## Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| `401 invalid_credentials` | Wrong email/password, inactive user, or lockout. | Use the configured dev Admin; wait 15 minutes if locked out. |
| `401` on refresh | Token already rotated, revoked, or expired. | Log in again. |
| `403` on diversity or audit logs | Role lacks the policy. | Use the dev Admin or an Auditor for audit logs. |
| `404` on blind profile creation | `applicationId` is wrong, or the application/candidate profile was not seeded. | Re-run step 2 with `Database__SeedOnStartup=true`, then use an `applicationId` from `GET /api/pipeline` (not a `jobId` or `candidateId`). |
| `400` with `jobId is required` | Missing query parameter. | Add `?jobId=<guid>` to `/api/diversity/report`. |
| Empty diversity output | Fewer than 5 consenting applications in a stage/group or consent missing. | Run the optional ten-candidate block; confirm `ConsentRecorded = 1`. |
| `429` | Rate limit exceeded. | Wait for `Retry-After`; login allows 5 per 10 minutes per IP. |
| `500` at startup about `Jwt:SecretKey` | Key missing or shorter than 32 bytes. | Set it with user secrets or `Jwt__SecretKey`. |
| Login fails after changing password | Demo Admin password changed. | Use the new password or reset the database. |
| HTTPS certificate warning | Local self-signed certificate. | Use the callback shown above for local demos only. |

## What this demo proves

- JWT authentication, role policies, and cache/security headers.
- Blind profile creation without candidate identity and with free-text PII redaction.
- Competency evaluation with computed overall score.
- Stage transition rules, immutable pipeline events, and audit logging.
- Criteria weight guards and fairness review findings.
- Consent-only diversity aggregation with a minimum group size of 5.
- Paginated audit log querying restricted to Auditor/Admin.
- Refresh rotation, reuse detection, password change revocation, and logout.
