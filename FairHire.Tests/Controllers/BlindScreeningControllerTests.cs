using System.Security.Claims;
using FairHire.API.Controllers;
using FairHire.API.Models.Requests;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class BlindScreeningControllerTests
{
    [Fact]
    public async Task Create_WhenProfileIsCreated_ReturnsCreatedAndUsesActorFromClaims()
    {
        var service = new FakeBlindScreeningService();
        var actorId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        service.CreateResult = new(FakeBlindScreeningService.CreateProfile(applicationId), true);
        var controller = CreateController(service, actorId);

        var action = await controller.Create(
            new CreateBlindProfileApiRequest(applicationId),
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(action.Result);
        Assert.Equal(nameof(BlindScreeningController.GetByApplicationId), created.ActionName);
        Assert.Equal(applicationId, ((BlindProfileDto)created.Value!).ApplicationId);
        Assert.Equal(actorId, service.LastCreateRequest!.ActorId);
        Assert.Equal(applicationId, service.LastCreateRequest.ApplicationId);
    }

    [Fact]
    public async Task Create_WhenProfileAlreadyExists_ReturnsOk()
    {
        var service = new FakeBlindScreeningService
        {
            CreateResult = new(FakeBlindScreeningService.CreateProfile(), false)
        };
        var controller = CreateController(service, Guid.NewGuid());

        var action = await controller.Create(
            new CreateBlindProfileApiRequest(Guid.NewGuid()),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(action.Result);
    }

    [Fact]
    public async Task GetByApplicationId_WhenFound_ReturnsOk()
    {
        var applicationId = Guid.NewGuid();
        var profile = FakeBlindScreeningService.CreateProfile(applicationId);
        var controller = CreateController(new FakeBlindScreeningService
        {
            ProfileResult = profile
        }, Guid.NewGuid());

        var action = await controller.GetByApplicationId(applicationId, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(profile, result.Value);
    }

    [Fact]
    public async Task GetByApplicationId_WhenMissing_ReturnsNotFound()
    {
        var controller = CreateController(new FakeBlindScreeningService(), Guid.NewGuid());

        var action = await controller.GetByApplicationId(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(action.Result);
    }

    [Fact]
    public async Task List_PassesPaginationAndStatusToService()
    {
        var service = new FakeBlindScreeningService();
        var controller = CreateController(service, Guid.NewGuid());

        await controller.List(2, 50, EvaluationStatus.Completed, CancellationToken.None);

        Assert.Equal(2, service.LastPagination!.Page);
        Assert.Equal(50, service.LastPagination.PageSize);
        Assert.Equal(EvaluationStatus.Completed, service.LastEvaluationStatus);
    }

    [Fact]
    public async Task SubmitEvaluation_UsesRouteApplicationAndActorFromClaims()
    {
        var service = new FakeBlindScreeningService();
        var actorId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var controller = CreateController(service, actorId);

        var action = await controller.SubmitEvaluation(
            applicationId,
            new SubmitEvaluationApiRequest(80m, 70m, 90m, 85m, "Good"),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(action.Result);
        Assert.Equal(applicationId, service.LastEvaluationRequest!.ApplicationId);
        Assert.Equal(actorId, service.LastEvaluationRequest.EvaluatorId);
        Assert.Equal("Good", service.LastEvaluationRequest.Feedback);
    }

    private static BlindScreeningController CreateController(FakeBlindScreeningService service, Guid userId)
    {
        var context = new DefaultHttpContext { User = CreatePrincipal(userId, "Recruiter") };
        return new BlindScreeningController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }

    internal static ClaimsPrincipal CreatePrincipal(Guid userId, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }
}
