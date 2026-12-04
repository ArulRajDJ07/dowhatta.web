using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Builder
{
    public interface IHiggsDataDispatcher
    {
        Task<IEnumerable<HiggsDataTemplate>> LoadDataAsync(HiggsField field, string? search = null);
    }

    public interface IHiggsDataLookupHandler
    {
        bool CanHandle(DataLookupDefinition lookup);

        Task<IEnumerable<HiggsDataTemplate>> HandleAsync(
            HiggsField field,
            DataLookupDefinition lookup,
            string? search = null);
    }
}
