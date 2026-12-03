using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FairHire.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.EnsureSchema(
                name: "audit");

            migrationBuilder.EnsureSchema(
                name: "privacy");

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Candidates",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CPF = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NormalizedCpf = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true, computedColumnSql: "REPLACE(REPLACE(REPLACE([CPF], '.', ''), '-', ''), ' ', '')", stored: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false, computedColumnSql: "UPPER(LTRIM(RTRIM([Email])))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candidates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Jobs",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Jobs", x => x.Id);
                    table.CheckConstraint("CK_Jobs_Status", "[Status] IN ('Draft', 'Open', 'Paused', 'Closed', 'Archived')");
                });

            migrationBuilder.CreateTable(
                name: "CandidateProfiles",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Education = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    YearsOfExperience = table.Column<int>(type: "int", nullable: false),
                    ProfessionalSummary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateProfiles", x => x.Id);
                    table.CheckConstraint("CK_CandidateProfiles_YearsOfExperience", "[YearsOfExperience] >= 0");
                    table.ForeignKey(
                        name: "FK_CandidateProfiles_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalSchema: "dbo",
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DiversitySurveys",
                schema: "privacy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RaceOrEthnicity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DisabilityStatus = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConsentRecorded = table.Column<bool>(type: "bit", nullable: false),
                    ConsentTimestamp = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiversitySurveys", x => x.Id);
                    table.CheckConstraint("CK_DiversitySurveys_Consent", "([ConsentRecorded] = 1 AND [ConsentTimestamp] IS NOT NULL) OR ([ConsentRecorded] = 0 AND [ConsentTimestamp] IS NULL)");
                    table.ForeignKey(
                        name: "FK_DiversitySurveys_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalSchema: "dbo",
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Applications",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrentStage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Applications", x => x.Id);
                    table.CheckConstraint("CK_Applications_CurrentStage", "[CurrentStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");
                    table.CheckConstraint("CK_Applications_Status", "[Status] IN ('Active', 'Hired', 'Rejected', 'Withdrawn')");
                    table.ForeignKey(
                        name: "FK_Applications_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalSchema: "dbo",
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Applications_Jobs_JobId",
                        column: x => x.JobId,
                        principalSchema: "dbo",
                        principalTable: "Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobSelectionCriteria",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Weight = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSelectionCriteria", x => x.Id);
                    table.CheckConstraint("CK_JobSelectionCriteria_Weight", "[Weight] > 0 AND [Weight] <= 100");
                    table.ForeignKey(
                        name: "FK_JobSelectionCriteria_Jobs_JobId",
                        column: x => x.JobId,
                        principalSchema: "dbo",
                        principalTable: "Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateCertifications",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Issuer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateCertifications", x => x.Id);
                    table.CheckConstraint("CK_CandidateCertifications_Dates", "[ExpiresAt] IS NULL OR [IssuedAt] IS NULL OR [ExpiresAt] >= [IssuedAt]");
                    table.ForeignKey(
                        name: "FK_CandidateCertifications_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalSchema: "dbo",
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateLanguages",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProficiencyLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateLanguages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateLanguages_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalSchema: "dbo",
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSkills",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProficiencyLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSkills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalSchema: "dbo",
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BlindProfiles",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnonymousCandidateCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Education = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    YearsOfExperience = table.Column<int>(type: "int", nullable: false),
                    ProfessionalSummary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EvaluationStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlindProfiles", x => x.Id);
                    table.CheckConstraint("CK_BlindProfiles_EvaluationStatus", "[EvaluationStatus] IN ('Pending', 'InProgress', 'Completed')");
                    table.CheckConstraint("CK_BlindProfiles_YearsOfExperience", "[YearsOfExperience] >= 0");
                    table.ForeignKey(
                        name: "FK_BlindProfiles_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CandidateEvaluations",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvaluatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TechnicalScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ExperienceScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ProblemSolvingScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CommunicationScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OverallScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateEvaluations", x => x.Id);
                    table.CheckConstraint("CK_CandidateEvaluations_Scores", "[TechnicalScore] >= 0 AND [TechnicalScore] <= 10 AND [ExperienceScore] >= 0 AND [ExperienceScore] <= 10 AND [ProblemSolvingScore] >= 0 AND [ProblemSolvingScore] <= 10 AND [CommunicationScore] >= 0 AND [CommunicationScore] <= 10 AND [OverallScore] >= 0 AND [OverallScore] <= 10");
                    table.ForeignKey(
                        name: "FK_CandidateEvaluations_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PipelineEvents",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousStage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NewStage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineEvents", x => x.Id);
                    table.CheckConstraint("CK_PipelineEvents_NewStage", "[NewStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");
                    table.CheckConstraint("CK_PipelineEvents_PreviousStage", "[PreviousStage] IS NULL OR [PreviousStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");
                    table.CheckConstraint("CK_PipelineEvents_StageChanged", "[PreviousStage] IS NULL OR [PreviousStage] <> [NewStage]");
                    table.ForeignKey(
                        name: "FK_PipelineEvents_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BlindProfileCertifications",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlindProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Issuer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlindProfileCertifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BlindProfileCertifications_BlindProfiles_BlindProfileId",
                        column: x => x.BlindProfileId,
                        principalSchema: "dbo",
                        principalTable: "BlindProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BlindProfileLanguages",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlindProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProficiencyLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlindProfileLanguages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BlindProfileLanguages_BlindProfiles_BlindProfileId",
                        column: x => x.BlindProfileId,
                        principalSchema: "dbo",
                        principalTable: "BlindProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BlindProfileSkills",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlindProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProficiencyLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlindProfileSkills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BlindProfileSkills_BlindProfiles_BlindProfileId",
                        column: x => x.BlindProfileId,
                        principalSchema: "dbo",
                        principalTable: "BlindProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Applications_AppliedAt",
                schema: "dbo",
                table: "Applications",
                column: "AppliedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CandidateId",
                schema: "dbo",
                table: "Applications",
                column: "CandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CandidateId_JobId",
                schema: "dbo",
                table: "Applications",
                columns: new[] { "CandidateId", "JobId" });

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CurrentStage",
                schema: "dbo",
                table: "Applications",
                column: "CurrentStage");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_JobId",
                schema: "dbo",
                table: "Applications",
                column: "JobId");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_Status",
                schema: "dbo",
                table: "Applications",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorId",
                schema: "audit",
                table: "AuditLogs",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityType_EntityId_Timestamp",
                schema: "audit",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                schema: "audit",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_BlindProfileCertifications_BlindProfileId",
                schema: "dbo",
                table: "BlindProfileCertifications",
                column: "BlindProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_BlindProfileLanguages_BlindProfileId",
                schema: "dbo",
                table: "BlindProfileLanguages",
                column: "BlindProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_BlindProfileSkills_BlindProfileId",
                schema: "dbo",
                table: "BlindProfileSkills",
                column: "BlindProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_BlindProfiles_EvaluationStatus",
                schema: "dbo",
                table: "BlindProfiles",
                column: "EvaluationStatus");

            migrationBuilder.CreateIndex(
                name: "UX_BlindProfiles_AnonymousCandidateCode",
                schema: "dbo",
                table: "BlindProfiles",
                column: "AnonymousCandidateCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_BlindProfiles_ApplicationId",
                schema: "dbo",
                table: "BlindProfiles",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateCertifications_CandidateProfileId",
                schema: "dbo",
                table: "CandidateCertifications",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateEvaluations_ApplicationId_EvaluatorId",
                schema: "dbo",
                table: "CandidateEvaluations",
                columns: new[] { "ApplicationId", "EvaluatorId" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateEvaluations_EvaluatorId",
                schema: "dbo",
                table: "CandidateEvaluations",
                column: "EvaluatorId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateLanguages_CandidateProfileId",
                schema: "dbo",
                table: "CandidateLanguages",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateProfiles_CandidateId",
                schema: "dbo",
                table: "CandidateProfiles",
                column: "CandidateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_CandidateProfileId",
                schema: "dbo",
                table: "CandidateSkills",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_CreatedAt",
                schema: "dbo",
                table: "Candidates",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "UX_Candidates_NormalizedCpf",
                schema: "dbo",
                table: "Candidates",
                column: "NormalizedCpf",
                unique: true,
                filter: "[CPF] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Candidates_NormalizedEmail",
                schema: "dbo",
                table: "Candidates",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiversitySurveys_ConsentRecorded",
                schema: "privacy",
                table: "DiversitySurveys",
                column: "ConsentRecorded");

            migrationBuilder.CreateIndex(
                name: "UX_DiversitySurveys_CandidateId",
                schema: "privacy",
                table: "DiversitySurveys",
                column: "CandidateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobSelectionCriteria_JobId_IsActive",
                schema: "dbo",
                table: "JobSelectionCriteria",
                columns: new[] { "JobId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status",
                schema: "dbo",
                table: "Jobs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status_CreatedAt",
                schema: "dbo",
                table: "Jobs",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PipelineEvents_ApplicationId_CreatedAt",
                schema: "dbo",
                table: "PipelineEvents",
                columns: new[] { "ApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PipelineEvents_NewStage",
                schema: "dbo",
                table: "PipelineEvents",
                column: "NewStage");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "BlindProfileCertifications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "BlindProfileLanguages",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "BlindProfileSkills",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateCertifications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateEvaluations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateLanguages",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSkills",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DiversitySurveys",
                schema: "privacy");

            migrationBuilder.DropTable(
                name: "JobSelectionCriteria",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PipelineEvents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "BlindProfiles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateProfiles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Applications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Candidates",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Jobs",
                schema: "dbo");
        }
    }
}
