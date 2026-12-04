using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Settings
{
    public class AppSettings
    {
        public static IConfiguration Configuration { get; set; }

        public static string ReadValue(string Key)
        {
            return Setting<string>(Key);
        }
        public static T Setting<T>(string name)
        {

            //string value = Configuration.GetValue<string>("appSettings:" + name);

            string value = string.Empty;

            if (value == null)
            {
                throw new Exception(String.Format("Could not find setting '{0}',", name));
            }

            return (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture);
        }

    }

}
