using Higgs.Blazor;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Factories
{
    public class FormPageControlDataFactory : IHiggsPageControlDataFactory
    {
        public HiggsFormType FormType => HiggsFormType.WizardForm;
        public HiggsPageControlData<TParent, TChild, TSelected> Create<TParent, TChild, TSelected>(
            HiggsControlType ControlType,
            TSelected selectedEntity,
            List<TParent> parentList,
            List<TChild>? childList = null,
            string pageTitle = null,
            string titlePropertyName = "Name",
            string pageTypeName = null,
            string descriptionTemplate = null,
            string bannerImagePath = null)
        {
            var pageBuilder = new HiggsPageControlData<TParent, TChild, TSelected>
            {
                Selected = selectedEntity
            };

            string title = pageTitle ?? $"{pageTypeName} Wizard";
            string description = descriptionTemplate?.Replace("{EntityName}", title)
                                 ?? $"Follow the steps to complete {pageTypeName} setup.";

            pageBuilder.Layout.ControlType = HiggsControlType.HiggsWizardView;
            pageBuilder.Layout.Banner.Name = title;
            pageBuilder.Layout.Banner.Description = description;
            pageBuilder.Layout.Banner.Image = bannerImagePath;
            pageBuilder.Layout.HasBanner = true;

            pageBuilder.Parent.Title = $"Available {pageTypeName} Steps";
            pageBuilder.Parent.Data = parentList;
            pageBuilder.Child.Data = childList ?? new List<TChild>();

            //pageBuilder.FormConfig = new HiggsFormConfig<TParent>
            //{
            //    IsMultiStep = true,
            //    ValidationRules = new Dictionary<string, string> { { "RequiredFields", "Name,Email" } },
            //    FormType = HiggsFormType.WizardForm
            //};

            return pageBuilder;
        }
    }
}
