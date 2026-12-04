
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Model;

namespace DoWhatta.Web.Products.StoreWings.Core.Interface
{
    public interface IAuthentication
    {
        public Task<UserInfo> LoginWithPassword(string PhoneNumber);
        public Task<UserInfo> LoginWithPhoneNumber(string PhoneNumber);
        public Task<bool> RegisterandLogin(UserInfo PhoneNumber);
        public Task<UserInfo> RegisterwithPhoneNumner(string PhoneNumber);
        public Task<bool> VerifyWithPassword(string PhoneNumber ,  string Password);
        public Task<bool> VerifyWithPhoneNumber(UserInfo UserInfo);
        public Task<bool> SetYourPassword(UserInfo UserInfo);
        UserInfo GetUserProfile(string User);
        void Remove(string User);
        bool Validate(string User);
        public Task<bool> Signout(UserInfo UserInfo);
    }
}
