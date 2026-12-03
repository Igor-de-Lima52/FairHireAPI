using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Domain.Enums;

namespace FairHire.Application.Interfaces.Services;

public interface IBlindScreeningService
{
    Task<Guid> CreateBlindProfileAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<Guid> CreateBlindProfileAsync(
        CreateBlindProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<BlindProfileCreationResult> CreateBlindProfileWithResultAsync(
        CreateBlindProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<BlindProfileDto?> GetBlindProfileAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BlindProfileDto>> ListBlindProfilesAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default);

    Task<CandidateEvaluationDto> SubmitEvaluationAsync(
        SubmitEvaluationRequest request,
        CancellationToken cancellationToken = default);
}
