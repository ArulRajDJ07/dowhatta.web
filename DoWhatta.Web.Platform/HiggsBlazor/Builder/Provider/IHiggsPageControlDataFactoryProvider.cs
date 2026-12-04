using Higgs.Blazor;
using Higgs.Blazor.Builder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Provider
{
    public  interface IHiggsPageControlDataFactoryProvider
    {
        IHiggsPageControlDataFactory GetFactory(HiggsFormType formType);
    }
}
