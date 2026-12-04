using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class JsonExtensions
    {
        public static Dictionary<string, object> ToDictionary(this string jsonString)
        {
            JObject jsonObject = JObject.Parse(jsonString);
            return jsonObject.ToDictionary();
        }

        public static Dictionary<string, object> ToDictionary(this JObject jsonObject)
        {
            var dictionary = new Dictionary<string, object>();

            foreach (var property in jsonObject.Properties())
            {
                dictionary.Add(property.Name, property.Value.ToObject<object>());
            }

            return dictionary;
        }

        public static List<Dictionary<string, object>> ToDictionaryList(this string jsonArrayString)
        {
            JArray jsonArray = JArray.Parse(jsonArrayString);
            return jsonArray.ToDictionaryList();
        }

        public static List<Dictionary<string, object>> ToDictionaryList(this JArray jsonArray)
        {
            var list = new List<Dictionary<string, object>>();

            foreach (JObject jsonObject in jsonArray)
            {
                list.Add(jsonObject.ToDictionary());
            }

            return list;
        }
    }

}




