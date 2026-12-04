using DoWhatta.Web.Platform.HiggsBlazor.Builder.Factories;
using Higgs.Blazor;
using Higgs.Blazor.Builder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Provider
{
    public class HiggsPageControlDataFactoryProvider : IHiggsPageControlDataFactoryProvider
    {
        private readonly Dictionary<HiggsFormType, IHiggsPageControlDataFactory> _factories;

        public HiggsPageControlDataFactoryProvider()
        {
            _factories = new Dictionary<HiggsFormType, IHiggsPageControlDataFactory>
        {
            { HiggsFormType.ListView, new ListingPageControlFactory() },
            { HiggsFormType.FormView, new FormPageControlDataFactory() },
            // Add others like Landing, Dashboard, etc.
        };
        }

        public IHiggsPageControlDataFactory GetFactory(HiggsFormType type)
        {
            if (_factories.TryGetValue(type, out var factory))
                return factory;

            throw new NotSupportedException($"No factory registered for page type: {type}");
        }
    }
}
