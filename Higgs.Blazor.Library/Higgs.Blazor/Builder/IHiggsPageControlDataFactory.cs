using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Builder
{
    public interface IHiggsPageControlDataFactory
    {
        HiggsFormType FormType { get; }
        HiggsPageControlData<TParent, TChild, TSelected> Create<TParent, TChild, TSelected>(
            HiggsControlType ControlType,
            TSelected selectedEntity,
            List<TParent> parentList,
            List<TChild>? childList = null,
            string Pagetitle = null,
            string titlePropertyName = "Name",
            string pagetypename = null,
            string descriptionTemplate = null,
            string bannerImagePath = null);
        
    }

}
