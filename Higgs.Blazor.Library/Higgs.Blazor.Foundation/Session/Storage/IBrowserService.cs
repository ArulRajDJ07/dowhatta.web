using System;
using System.ComponentModel.DataAnnotations;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.User;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    public interface IBrowserService
    {
        Task<UserPreference> GetUserPreference();

        Task SaveUserPreference(UserPreference preference);

        Task SaveUserInfo(string token, UserModel model = null);

        Task SaveUserInfo(TokenModel token, string emailId, UserModel model = null);
    }
}