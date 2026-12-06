/*
  Dados de demonstração do FairHire (baseado no docs/DEMO.md).
  A API não expõe endpoints para criar candidatos, perfis e candidaturas,
  então este script cria 30 candidaturas na vaga "Backend Engineer":
    - 14 em Applied, 10 em Screening e 6 em Interview
    - todas com perfil profissional (permite criar o perfil cego de qualquer uma)
    - todas com autodeclaração consentida (gênero, raça/etnia e deficiência)
  Pode rodar mais de uma vez: registros existentes não são duplicados.
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @JobId uniqueidentifier;

SELECT TOP (1) @JobId = Id
FROM dbo.Jobs
WHERE Title = N'Backend Engineer'
ORDER BY CreatedAt;

IF @JobId IS NULL
    THROW 50000, N'Vaga Backend Engineer ainda não existe. A API precisa terminar o seed primeiro.', 1;

DECLARE @Indice int = 1;
DECLARE @Email nvarchar(320);
DECLARE @Nome nvarchar(200);
DECLARE @Genero nvarchar(100);
DECLARE @Raca nvarchar(100);
DECLARE @Deficiencia nvarchar(100);
DECLARE @Etapa nvarchar(30);
DECLARE @Anos int;
DECLARE @CandidatoId uniqueidentifier;
DECLARE @PerfilId uniqueidentifier;
DECLARE @CandidaturaId uniqueidentifier;

WHILE @Indice <= 30
BEGIN
    SET @Email = CONCAT(N'candidato', @Indice, N'@example.test');
    SET @Nome = CONCAT(N'Candidato Demo ', @Indice);
    SET @Genero = CASE WHEN @Indice % 2 = 1 THEN N'Female' ELSE N'Male' END;
    SET @Raca = CASE @Indice % 3 WHEN 0 THEN N'White' WHEN 1 THEN N'Brown' ELSE N'Black' END;
    SET @Deficiencia = CASE WHEN @Indice % 6 = 0 THEN N'Yes' ELSE N'No' END;
    SET @Etapa = CASE WHEN @Indice <= 14 THEN N'Applied' WHEN @Indice <= 24 THEN N'Screening' ELSE N'Interview' END;
    SET @Anos = 1 + (@Indice % 10);
    SET @CandidatoId = NULL;
    SET @PerfilId = NULL;
    SET @CandidaturaId = NULL;

    SELECT @CandidatoId = Id FROM dbo.Candidates WHERE Email = @Email;

    IF @CandidatoId IS NULL
    BEGIN
        SET @CandidatoId = NEWID();
        INSERT INTO dbo.Candidates (Id, FullName, Email, Phone, CreatedAt)
        VALUES (@CandidatoId, @Nome, @Email, CONCAT(N'(11) 9', RIGHT(CONCAT(N'0000', @Indice), 4), N'-', RIGHT(CONCAT(N'0000', @Indice * 7), 4)), SYSUTCDATETIME());
    END;

    SELECT @PerfilId = Id FROM dbo.CandidateProfiles WHERE CandidateId = @CandidatoId;

    IF @PerfilId IS NULL
    BEGIN
        SET @PerfilId = NEWID();

        -- O resumo contém nome, e-mail e telefone de propósito: o perfil cego deve removê-los.
        INSERT INTO dbo.CandidateProfiles (Id, CandidateId, Education, YearsOfExperience, ProfessionalSummary, CreatedAt)
        VALUES (
            @PerfilId,
            @CandidatoId,
            CASE @Indice % 3 WHEN 0 THEN N'BSc Computer Science' WHEN 1 THEN N'Tecnólogo em Análise e Desenvolvimento de Sistemas' ELSE N'BSc Information Systems' END,
            @Anos,
            CONCAT(@Nome, N' é desenvolvedor(a) back-end com ', @Anos, N' anos de experiência em APIs .NET e SQL Server. Contato: ', @Email, N'.'),
            SYSUTCDATETIME());

        INSERT INTO dbo.CandidateSkills (Id, CandidateProfileId, Name, ProficiencyLevel)
        VALUES
            (NEWID(), @PerfilId, N'C#', CASE WHEN @Anos >= 6 THEN N'Advanced' ELSE N'Intermediate' END),
            (NEWID(), @PerfilId, N'SQL Server', N'Intermediate'),
            (NEWID(), @PerfilId, N'ASP.NET Core', CASE WHEN @Anos >= 4 THEN N'Advanced' ELSE N'Beginner' END);

        INSERT INTO dbo.CandidateLanguages (Id, CandidateProfileId, Language, ProficiencyLevel)
        VALUES
            (NEWID(), @PerfilId, N'Portuguese', N'Native'),
            (NEWID(), @PerfilId, N'English', CASE WHEN @Indice % 2 = 0 THEN N'Advanced' ELSE N'Intermediate' END);

        IF @Indice % 4 = 0
            INSERT INTO dbo.CandidateCertifications (Id, CandidateProfileId, Name, Issuer, IssuedAt, ExpiresAt)
            VALUES (NEWID(), @PerfilId, N'Azure Fundamentals', N'Microsoft', NULL, NULL);
    END;

    SELECT @CandidaturaId = Id FROM dbo.Applications WHERE CandidateId = @CandidatoId AND JobId = @JobId;

    IF @CandidaturaId IS NULL
    BEGIN
        INSERT INTO dbo.Applications (Id, CandidateId, JobId, CurrentStage, Status, AppliedAt)
        VALUES (NEWID(), @CandidatoId, @JobId, @Etapa, N'Active', DATEADD(DAY, -@Indice, SYSUTCDATETIME()));
    END;

    IF NOT EXISTS (SELECT 1 FROM privacy.DiversitySurveys WHERE CandidateId = @CandidatoId)
    BEGIN
        INSERT INTO privacy.DiversitySurveys
            (Id, CandidateId, Gender, RaceOrEthnicity, DisabilityStatus, ConsentRecorded, ConsentTimestamp, CreatedAt)
        VALUES (NEWID(), @CandidatoId, @Genero, @Raca, @Deficiencia, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
    END;

    SET @Indice = @Indice + 1;
END;

SELECT COUNT(*) AS CandidaturasDemo FROM dbo.Applications WHERE JobId = @JobId;
