namespace FairHire.API.Authentication;

public static class AppPolicies
{
    public const string BlindScreeningRead = "BlindScreeningRead";
    public const string BlindScreeningEvaluate = "BlindScreeningEvaluate";
    public const string SelectionPipeline = "SelectionPipeline";
    public const string PipelineMetrics = "PipelineMetrics";
    public const string DiversityAnalytics = "DiversityAnalytics";
    public const string FairnessAuditWrite = "FairnessAuditWrite";
    public const string FairnessAuditRead = "FairnessAuditRead";
    public const string AuditLogsRead = "AuditLogsRead";
    public const string UserManagement = "UserManagement";
}
