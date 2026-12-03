using FairHire.Application.Common.Pagination;

namespace FairHire.Tests.Domain;

public sealed class PaginationTests
{
    [Fact]
    public void TotalPages_WithPartialLastPage_RoundsUp()
    {
        var result = new PagedResult<int>(Array.Empty<int>(), page: 2, pageSize: 20, totalItems: 41);

        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public void TotalPages_WithNoItems_IsZero()
    {
        var result = new PagedResult<int>(Array.Empty<int>(), page: 1, pageSize: 20, totalItems: 0);

        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public void Constructor_WithInvalidPage_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PagedResult<int>(Array.Empty<int>(), page: 0, pageSize: 20, totalItems: 10));
    }

    [Fact]
    public void PaginationRequest_ClampsValues()
    {
        var request = new PaginationRequest { Page = 0, PageSize = 500 };

        Assert.Equal(1, request.Page);
        Assert.Equal(PaginationRequest.MaxPageSize, request.PageSize);
        Assert.Equal(0, request.Skip);
    }
}
