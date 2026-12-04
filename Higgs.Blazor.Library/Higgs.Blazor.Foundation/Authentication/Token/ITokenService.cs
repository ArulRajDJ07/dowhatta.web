using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Extension;

namespace Higgs.Blazor.Foundation.Authentication.Token
{
    public interface ITokenService
    {
        Task<TokenModel?> GetToken(TokenRequestModel tenant, AcquireTokenDTO dto);

        Task<TokenModel?> GetRefreshToken();

        Task RevokeToken();
    }
}
