using FairHire.API.Controllers;
using FairHire.API.Models.Requests;
using FairHire.Application.DTOs.FairnessAudit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class FairnessAuditControllerTests
{
    [Fact]
    public async Task CreateCriterion_UsesRouteJobAndActorFromClaims()
    {
        var service = new FakeFairnessAuditService();
        var actorId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        service.CreateResult = FakeFairnessAuditService.CreateCriterion(jobId);
        var controller = CreateController(service, actorId);

        var action = await controller.CreateCriterion(
            jobId,
            new CreateCriterionApiRequest("Technical", 50m, "Depth", true),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(action.Result);
        Assert.Equal(jobId, service.LastCreateRequest!.JobId);
        Assert.Equal(actorId, service.LastCreateRequest.ActorId);
    }

    [Fact]
    public async Task GetCriteria_ReturnsOkWithCriteria()
    {
        var service = new FakeFairnessAuditService();
        var controller = CreateController(service, Guid.NewGuid());
        var jobId = Guid.NewGuid();

        var action = await controller.GetCriteria(jobId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.CriteriaResult, result.Value);
        Assert.Equal(jobId, service.LastGetCriteriaJobId);
    }

    [Fact]
    public async Task RunAudit_ReturnsOkWithFindings()
    {
        var service = new FakeFairnessAuditService
        {
            AuditResult = ["Weights total 80 instead of 100."]
        };
        var controller = CreateController(service, Guid.NewGuid());
        var jobId = Guid.NewGuid();

        var action = await controller.RunAudit(jobId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.AuditResult, result.Value);
        Assert.Equal(jobId, service.LastAuditJobId);
    }

    [Fact]
    public async Task UpdateCriterion_UsesRouteValuesAndActorFromClaims()
    {
        var service = new FakeFairnessAuditService();
        var actorId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var criterionId = Guid.NewGuid();
        var controller = CreateController(service, actorId);

        await controller.UpdateCriterion(
            jobId,
            criterionId,
            new UpdateCriterionApiRequest("Technical", 60m, "Depth", false),
            CancellationToken.None);

        Assert.Equal(jobId, service.LastUpdateRequest!.JobId);
        Assert.Equal(criterionId, service.LastUpdateRequest.CriterionId);
        Assert.Equal(actorId, service.LastUpdateRequest.ActorId);
        Assert.False(service.LastUpdateRequest.IsActive);
    }

    [Fact]
    public async Task GetAuditLogs_PassesQueryToService()
    {
        var service = new FakeFairnessAuditService();
        var controller = CreateController(service, Guid.NewGuid());
        var query = new AuditLogQuery(2, 15, null, "StageChanged", "Application");

        await controller.GetAuditLogs(query, CancellationToken.None);

        Assert.Same(query, service.LastAuditLogQuery);
    }

    private static FairnessAuditController CreateController(FakeFairnessAuditService service, Guid userId)
    {
        var context = new DefaultHttpContext
        {
            User = BlindScreeningControllerTests.CreatePrincipal(userId, "HRManager")
        };
        return new FairnessAuditController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
