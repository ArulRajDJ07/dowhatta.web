using System;
using System.Text.Json;
using Newtonsoft.Json.Linq;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Session.User;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Extension;
using Higgs.Blazor.Foundation.Model;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    public class BrowserService : IBrowserService
    {
        private BrowserStorage _BrowserStorage;
        private IDoWhattaContextService _ContextService;

        public BrowserService(BrowserStorage browserStorage, IDoWhattaContextService contextService)
        {
            _BrowserStorage = browserStorage;
            _ContextService = contextService;
        }

        public async Task<UserSession> GetCurrentUser()
        {
            var CurrentUser = new UserSession();

            var preference = await _BrowserStorage.Get(AppSetting.CurrentUser);

            if (string.IsNullOrWhiteSpace(preference))
                return CurrentUser;

            var userPreference = JsonSerializer.Deserialize<UserSession>(preference);

            if (userPreference == null)
                return CurrentUser;

            return userPreference;
        }

        public async Task<UserPreference> GetUserPreference()
        {
            var defaultPreference = new UserPreference { IsDark = false, Mobile = true };

            var preference = await _BrowserStorage.Get(AppSetting.UserPreference);

            if (string.IsNullOrWhiteSpace(preference))
                return defaultPreference;

            var userPreference = JsonSerializer.Deserialize<UserPreference>(preference);

            if (userPreference == null)
                return defaultPreference;

            return userPreference;
        }

        public async Task SaveCurrentUser(UserSession CurrentUser)
        {
            string serializedObject = JsonSerializer.Serialize(CurrentUser);
            await _BrowserStorage.Set(AppSetting.CurrentUser, serializedObject);
        }

        public async Task SaveUserPreference(UserPreference preference)
        {
            string serializedObject = JsonSerializer.Serialize(preference);
            await _BrowserStorage.Set(AppSetting.UserPreference, serializedObject);
        }

        public async Task SaveUserInfo(string token, UserModel model = null)
        {
            var tokenRaw = token;

            tokenRaw = tokenRaw.Split('.')[1];
            tokenRaw = tokenRaw.ToUTF8();

            var user = JObject.Parse(tokenRaw);
            var name = user["name"]?.ToString();
            var emails = user["emails"] as JArray;
            var tenantUrl = user["extension_TenantUrl"]?.ToString();

            if (emails != null)
                await _BrowserStorage.Set("Email", emails[0].ToString());

            // Let the stored context finish loading first, so a late load can't replace what is set below.
            await _ContextService.InitializeAsync();
            var context = _ContextService.Current;
            context.Token = token;
            context.User = new UserModel();
            context.TenantApiUrl = model.Tenant.TenantURL;
            context.RefreshTokenUrl = model.Tenant.RefreshTokenUrl;
            context.User.Email = model.Email;
            context.User.FirstName = model.FirstName;
            context.User.LastName = model.LastName;
            context.User.ModifiedDate = model.ModifiedDate;

            string serializedObject = JsonSerializer.Serialize(context);
            await _BrowserStorage.Set(AppSetting.AppContext, serializedObject);
        }

        public async Task SaveUserInfo(TokenModel token, string emailId, UserModel model = null)
        {
            var tokenRaw = token;

            if (!string.IsNullOrEmpty(emailId))
                await _BrowserStorage.Set("Email", emailId);

            // A sign-in starts a new session: a fresh context, never the one left in this browser by a previous user
            // (which may still be loading from storage). Setting it also drops any load that is still in flight.
            var context = new DoWhattaContext();
            context.Token = token.Token;
            context.RefreshToken = token.RefreshToken;

            context.User = new UserModel();
            context.TenantApiUrl = model.Tenant.TenantURL;
            context.RefreshTokenUrl = model.Tenant.RefreshTokenUrl;
            context.User.Email = emailId;
            context.User.FirstName = model.FirstName;
            context.User.LastName = model.LastName;
            context.User.ModifiedDate = model.ModifiedDate;

            _ContextService.SetContext(context);
            string serializedObject = JsonSerializer.Serialize(context);
            await _BrowserStorage.Set(AppSetting.AppContext, serializedObject);
        }
    }
}


