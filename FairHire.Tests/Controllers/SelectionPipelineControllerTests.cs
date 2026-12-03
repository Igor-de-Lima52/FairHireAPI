using FairHire.API.Controllers;
using FairHire.API.Models.Requests;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class SelectionPipelineControllerTests
{
    [Fact]
    public async Task AdvanceStage_UsesActorFromClaims()
    {
        var service = new FakeSelectionPipelineService();
        var actorId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var controller = CreateController(service, actorId);

        var action = await controller.AdvanceStage(
            applicationId,
            new AdvanceStageApiRequest(ApplicationStage.Screening, "Screening", "Notes"),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(action.Result);
        Assert.Equal(applicationId, service.LastAdvanceRequest!.ApplicationId);
        Assert.Equal(actorId, service.LastAdvanceRequest.ChangedBy);
        Assert.Equal(ApplicationStage.Screening, service.LastAdvanceRequest.NewStage);
    }

    [Fact]
    public async Task GetHistory_WhenFound_ReturnsOk()
    {
        var service = new FakeSelectionPipelineService();
        var controller = CreateController(service, Guid.NewGuid());

        var action = await controller.GetHistory(Guid.NewGuid(), CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.HistoryResult, result.Value);
    }

    [Fact]
    public async Task GetMetrics_ReturnsOk()
    {
        var service = new FakeSelectionPipelineService();
        var controller = CreateController(service, Guid.NewGuid());

        var action = await controller.GetMetrics(CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.MetricsResult, result.Value);
    }

    [Fact]
    public async Task List_PassesFiltersToService()
    {
        var service = new FakeSelectionPipelineService();
        var controller = CreateController(service, Guid.NewGuid());
        var jobId = Guid.NewGuid();

        var action = await controller.List(3, 25, ApplicationStage.Interview, ApplicationStatus.Active, jobId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.ListResult, result.Value);
        Assert.Equal(3, service.LastListRequest!.Page);
        Assert.Equal(25, service.LastListRequest.PageSize);
        Assert.Equal(ApplicationStage.Interview, service.LastListRequest.Stage);
        Assert.Equal(ApplicationStatus.Active, service.LastListRequest.Status);
        Assert.Equal(jobId, service.LastListRequest.JobId);
    }

    private static SelectionPipelineController CreateController(FakeSelectionPipelineService service, Guid userId)
    {
        var context = new DefaultHttpContext
        {
            User = BlindScreeningControllerTests.CreatePrincipal(userId, "Recruiter")
        };
        return new SelectionPipelineController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
