
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Model;

namespace DoWhatta.Web.Products.StoreWings.Core.Interface
{
    public  interface INotification
    {
        public string SentMessage(NotificationModel Notify);
    }
}
