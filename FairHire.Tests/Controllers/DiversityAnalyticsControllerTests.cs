using FairHire.API.Controllers;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class DiversityAnalyticsControllerTests
{
    [Fact]
    public async Task GetFunnel_ForJob_ReturnsReport()
    {
        var service = new FakeDiversityAnalyticsService();
        var jobId = Guid.NewGuid();
        var controller = CreateController(service);

        var action = await controller.GetFunnel(jobId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.FunnelResult, result.Value);
        Assert.Equal(jobId, service.LastFunnelJobId);
    }

    [Fact]
    public async Task GetComparison_ForJob_ReturnsComparison()
    {
        var service = new FakeDiversityAnalyticsService();
        var jobId = Guid.NewGuid();
        var controller = CreateController(service);

        var action = await controller.GetComparison(jobId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(service.ComparisonResult, result.Value);
        Assert.Equal(jobId, service.LastComparisonJobId);
    }

    [Fact]
    public async Task GetReport_WithoutJobId_ReturnsBadRequest()
    {
        var controller = CreateController(new FakeDiversityAnalyticsService());

        var action = await controller.GetReport(Guid.Empty, 1, 20, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(action.Result);
    }

    [Fact]
    public async Task GetReport_WithJobId_PassesRequest()
    {
        var service = new FakeDiversityAnalyticsService();
        var controller = CreateController(service);
        var jobId = Guid.NewGuid();

        await controller.GetReport(jobId, 2, 10, ApplicationStage.Interview, CancellationToken.None);

        Assert.Equal(jobId, service.LastReportRequest!.JobId);
        Assert.Equal(2, service.LastReportRequest.Page);
        Assert.Equal(ApplicationStage.Interview, service.LastReportRequest.Stage);
    }

    private static DiversityAnalyticsController CreateController(FakeDiversityAnalyticsService service)
    {
        var context = new DefaultHttpContext
        {
            User = BlindScreeningControllerTests.CreatePrincipal(Guid.NewGuid(), "Auditor")
        };
        return new DiversityAnalyticsController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
