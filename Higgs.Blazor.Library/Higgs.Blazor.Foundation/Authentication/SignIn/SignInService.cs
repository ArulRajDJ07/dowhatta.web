using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Logging;

namespace Higgs.Blazor.Foundation.Authentication.SignIn
{
    public enum SignInStatus
    {
        Success,
        /// <summary>Phone number or password missing.</summary>
        MissingCredentials,
        /// <summary>The API rejected the phone number / password (401 or 400).</summary>
        InvalidCredentials,
        /// <summary>The sign-in API couldn't be reached or timed out.</summary>
        Unreachable,
        /// <summary>Anything else (server error, unexpected response).</summary>
        Failed
    }

    public sealed record SignInResult(SignInStatus Status, TokenModel? Token = null)
    {
        public bool Succeeded => Status == SignInStatus.Success;

        /// <summary>A message to show the user; null on success.</summary>
        public string? Message => Status switch
        {
            SignInStatus.Success => null,
            SignInStatus.MissingCredentials => "Enter your mobile number and password.",
            SignInStatus.InvalidCredentials => "That mobile number and password don't match. Please try again.",
            SignInStatus.Unreachable => "We couldn't reach the server. Check your connection and try again.",
            _ => "Something went wrong while signing in. Please try again."
        };
    }

    public interface ISignInService
    {
        /// <summary>
        /// Requests a token for the phone number and password and, on success, saves the signed-in user (token,
        /// refresh token, tenant URLs) to the app context and browser storage. Never throws.
        /// </summary>
        Task<SignInResult> SignInAsync(TokenRequestModel tenant, string? phoneNumber, string? password, CancellationToken cancellationToken = default);
    }

    /// <summary>The one sign-in flow every product's login page uses.</summary>
    public class SignInService : ISignInService
    {
        private readonly ITokenService _tokens;
        private readonly IBrowserService _browser;
        private readonly ILogger<SignInService> _logger;

        public SignInService(ITokenService tokens, IBrowserService browser, ILogger<SignInService> logger)
        {
            _tokens = tokens;
            _browser = browser;
            _logger = logger;
        }

        public async Task<SignInResult> SignInAsync(TokenRequestModel tenant, string? phoneNumber, string? password, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrEmpty(password))
                return new SignInResult(SignInStatus.MissingCredentials);

            var result = await _tokens.RequestTokenAsync(tenant, new AcquireTokenDTO { PhoneNumber = phoneNumber.Trim(), Password = password }, cancellationToken);
            if (!result.Succeeded || result.Token == null)
                return result;

            try
            {
                await _browser.SaveUserInfo(result.Token, phoneNumber.Trim(), new UserModel { Email = phoneNumber.Trim(), Tenant = tenant });
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Signed in but couldn't save the session");
                return new SignInResult(SignInStatus.Failed);
            }
        }
    }
}
