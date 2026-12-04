using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Model
{
    public class NotificationModel
    {
        public string To { get; set; }
        public string From { get; set; }
        public string Message { get; set; }
    }
}
