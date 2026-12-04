
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Model;

namespace DoWhatta.Web.Products.StoreWings.Core.Interface
{
    public interface ISessionHandler
    {
        void Add(string Key, object Value);
        T Get<T>(string Key);
        void Remove(string Key);
        bool Validate(string Key);
    }


    public interface IAppSession
    {
        void Add(UserInfo Value);
        T Get<T>();
        void Remove(string Key);
        bool Validate();
    }
}
