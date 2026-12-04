using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Interface;
using DoWhatta.Web.Products.StoreWings.Core.Model;
using Microsoft.Extensions.Configuration;
using Twilio.Clients;
using Twilio.Rest.Api.V2010.Account;

namespace DoWhatta.Web.Products.StoreWings.Core.Service
{
    public class NotificationService : INotification
    {
        public ITwilioRestClient TwilioClientProvider;
        public IConfiguration Config;
        public NotificationService(IConfiguration _config,ITwilioRestClient  twilioRestClient)
        {
            TwilioClientProvider = twilioRestClient;
            Config = _config;
        }
        public string SentMessage(NotificationModel Notify)
        {
            var message = MessageResource.Create(
                   body: Notify.Message,
                   from: new Twilio.Types.PhoneNumber(Config["Twilio:PhoneNumber"]),
                   to: new Twilio.Types.PhoneNumber("+91" + Notify.To),
                  client: TwilioClientProvider);

            return message.Sid;
        } 
    }
}
