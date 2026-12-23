using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>Signs the user in with a token pair a flow received (onboarding's OTP verify), as the login page does.</summary>
    public interface IRuntimeSignIn
    {
        Task<bool> SignInAsync(string token, string? refreshToken, string? phoneNumber);
    }

    public sealed class RuntimeSignIn : IRuntimeSignIn
    {
        private readonly IBrowserService _browser;
        private readonly DoWhatta.Web.Platform.Service.Settings.DoWhattaAPISetting _settings;
        private readonly ILogger<RuntimeSignIn> _logger;

        public RuntimeSignIn(IBrowserService browser, DoWhatta.Web.Platform.Service.Settings.DoWhattaAPISetting settings, ILogger<RuntimeSignIn> logger)
        {
            _browser = browser;
            _settings = settings;
            _logger = logger;
        }

        public async Task<bool> SignInAsync(string token, string? refreshToken, string? phoneNumber)
        {
            var tenant = new TokenRequestModel
            {
                DefaultAccessTokenScopes = _settings.TokenUrl, TenantURL = _settings.BaseUrl, BaseUrl = _settings.BaseUrl,
                TokenUrl = _settings.TokenUrl, RefreshTokenUrl = _settings.RefreshTokenUrl,
            };
            try
            {
                var who = phoneNumber?.Trim() ?? "";
                await _browser.SaveUserInfo(new TokenModel { Token = token, RefreshToken = refreshToken ?? "" }, who, new UserModel { Email = who, Tenant = tenant });
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Onboarding returned a token but the session couldn't be saved");
                return false;
            }
        }
    }
}
