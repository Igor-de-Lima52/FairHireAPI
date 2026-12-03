using FairHire.Application.DTOs.Authentication;

namespace FairHire.Application.Interfaces.Services;

public interface IAccessTokenIssuer
{
    AccessTokenResult Issue(Guid userId, IEnumerable<string> roles);
}
