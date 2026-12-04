using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using DoWhatta.Web.Products.StoreWings.Core.Data;
using DoWhatta.Web.Products.StoreWings.Core.Interface;
using DoWhatta.Web.Products.StoreWings.Core.Model;
using DoWhatta.Web.Products.StoreWings.Core.Settings;
using EFAsyncExtensions = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions;

namespace DoWhatta.Web.Products.StoreWings.Core.Service
{
    public class AuthenticationService : IAuthentication
    {
        #region Private members
        private StoreWingsDbContext iDashBoardData;
        private INotification iNotification;
        private ISessionHandler iSession;
        #endregion

        public AuthenticationService(StoreWingsDbContext dbContext, INotification _Notification,ISessionHandler sessionHandler)
        {
            this.iDashBoardData = dbContext;
            this.iNotification = _Notification;
            this.iSession = sessionHandler;
        }

      

        public async Task<UserInfo> LoginWithPassword(string PhoneNumber)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == PhoneNumber && x.UserStatus == 3);
                if (ValidateUser != null)
                {
                    ValidateUser.Verifcation = RandomGenerator.Number().ToString();
                    iDashBoardData.Update(ValidateUser);
                    await iDashBoardData.SaveChangesAsync();

                    ValidateUser.Password = string.Empty;
                    return ValidateUser;
                }                    
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<UserInfo> LoginWithPhoneNumber(string PhoneNumber)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == PhoneNumber && x.UserStatus == 3);
                if (ValidateUser != null)
                {
                    ValidateUser.Verifcation = RandomGenerator.Number().ToString();
                    iDashBoardData.Update(ValidateUser);
                    await iDashBoardData.SaveChangesAsync();

                    if (AppSettings.Setting<string>(Key.Deployment) == "PROD")
                    {
                        string Message = "Your OTP for StoreWings Login & Registration is " + ValidateUser.Verifcation.ToString() + ". Valid for 15 mins. NEVER share OTP with anyone.";
                        iNotification.SentMessage(new NotificationModel { To = PhoneNumber, Message = Message });
                    }

                    ValidateUser.Verifcation = string.Empty;
                    return ValidateUser;
                }
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<bool> VerifyWithPassword(string PhoneNumber, string  Password)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == PhoneNumber && x.Password == Password);
                if (ValidateUser != null)
                {
                    iSession.Add(ValidateUser.PhoneNumber, ValidateUser);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<bool> Signout(UserInfo UserInfo)
        {
            List<UserInfo> UserInfoList = new List<UserInfo>();
            UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
            UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == UserInfo.PhoneNumber);
            iSession.Remove(ValidateUser.PhoneNumber);
            return true;
        }

        public async Task<bool> RegisterandLogin(UserInfo UserInfo)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == UserInfo.PhoneNumber &&  x.UserStatus == 1);
                if (ValidateUser != null)
                {
                    ValidateUser.Password = UserInfo.Password;
                    ValidateUser.UserStatus = 3;
                    iDashBoardData.Update(ValidateUser);
                    await iDashBoardData.SaveChangesAsync();

                    iSession.Add(ValidateUser.PhoneNumber, ValidateUser);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<UserInfo> RegisterwithPhoneNumner(string PhoneNumber)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == PhoneNumber && x.UserStatus == 1);
                if (ValidateUser != null)
                {
                    ValidateUser.Verifcation = RandomGenerator.Number().ToString();
                    iDashBoardData.Update(ValidateUser);
                    await iDashBoardData.SaveChangesAsync();

                    if (AppSettings.Setting<string>(Key.Notify) == "true")
                    {
                        string Message = "Your OTP for StoreWings Login & Registration is " + ValidateUser.Verifcation.ToString() + ". Valid for 15 mins. NEVER share OTP with anyone.";
                        iNotification.SentMessage(new NotificationModel { To = PhoneNumber, Message = Message });
                    }

                    ValidateUser.Verifcation = string.Empty;
                    return ValidateUser;
                }
                else
                    return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<bool> SetYourPassword(UserInfo UserInfo)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == UserInfo.PhoneNumber && x.UserStatus == 1);
                if (ValidateUser != null)
                {
                    ValidateUser.Password = UserInfo.Password;
                    ValidateUser.UserStatus = 3;
                    iDashBoardData.Update(ValidateUser);
                    await iDashBoardData.SaveChangesAsync();

                    iSession.Add(ValidateUser.PhoneNumber, ValidateUser);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<bool> VerifyWithPhoneNumber(UserInfo UserInfo)
        {
            try
            {
                List<UserInfo> UserInfoList = new List<UserInfo>();
                UserInfoList = await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo);
                UserInfo ValidateUser = UserInfoList.FirstOrDefault(x => x.PhoneNumber == UserInfo.PhoneNumber  && x.Verifcation == UserInfo.Verifcation);
                if (ValidateUser != null)
                {
                    iSession.Add(ValidateUser.PhoneNumber, ValidateUser);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public UserInfo GetUserProfile(string UserKey)
        {
            if (iSession != null)
            {
                
                return iSession.Get<UserInfo>(UserKey); 
            }
            else
                return null;
        }
        public void Remove(string User)
        {
            throw new NotImplementedException();
        }

        public bool Validate(string UserKey)
        {
            if (iSession != null)
            {
                iSession.Validate(UserKey);
                return true;
            }
            else
                return false;
        }

       
    }
}
