using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Extension;

namespace Higgs.Blazor.Foundation.Authentication.Token
{
    public interface ITokenService
    {
        Task<TokenModel?> GetToken(TokenRequestModel tenant, AcquireTokenDTO dto);

        /// <summary>Like GetToken, but says why it failed (wrong credentials, server unreachable, ...). Never throws.</summary>
        Task<Higgs.Blazor.Foundation.Authentication.SignIn.SignInResult> RequestTokenAsync(TokenRequestModel tenant, AcquireTokenDTO dto, CancellationToken cancellationToken = default);

        Task<TokenModel?> GetRefreshToken();

        Task RevokeToken();
    }
}
