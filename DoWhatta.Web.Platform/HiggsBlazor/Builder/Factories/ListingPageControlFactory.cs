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
    public class ListingPageControlFactory : IHiggsPageControlDataFactory
    {
        public HiggsFormType FormType => HiggsFormType.ListView;
        public HiggsPageControlData<TParent, TChild, TSelected> Create<TParent, TChild, TSelected>(
            HiggsControlType ControlType,
           TSelected selectedEntity,
           List<TParent> parentList,
           List<TChild>? childList = null,
           string Pagetitle = null,
           string titlePropertyName = "Name",
           string pagetypename = null,
           string descriptionTemplate = null,
           string bannerImagePath = null)  // <-- Pass string path here
        {
            var pageBuilder = new HiggsPageControlData<TParent, TChild, TSelected>();

            // Set Selected
            pageBuilder.Selected = selectedEntity;

            // Dynamic Title & Description
            var titleProp = typeof(TSelected).GetProperty(titlePropertyName);
            string title = Pagetitle != null ? Pagetitle : $" Manage {pagetypename}";

            string description = descriptionTemplate?.Replace("{EntityName}", title)
                                ?? $"Manage the {pagetypename} of {title} dynamically";

            // Banner setup
            pageBuilder.Layout.ControlType = ControlType;
            pageBuilder.Layout.Banner.Name = title;
            pageBuilder.Layout.Banner.Description = description;

            if (!string.IsNullOrWhiteSpace(bannerImagePath))
                pageBuilder.Layout.Banner.Image = bannerImagePath;

            pageBuilder.Layout.Banner.ActionName = $"Add New {pagetypename}";
            pageBuilder.Layout.Banner.TagLine = $"Add New {pagetypename}";
            pageBuilder.Layout.Banner.IsShowTagLine = false;
            pageBuilder.Layout.Banner.IsVisble = true;
            pageBuilder.Layout.HasBanner = true;

            // Parent / Child data

            pageBuilder.Parent.Title = $"List of Available {pagetypename}";

            var parentDescriptionProp = typeof(TSelected).GetProperty("Description");
            var parentDescriptionValue = parentDescriptionProp?.GetValue(selectedEntity)?.ToString();
            pageBuilder.Parent.Description = parentDescriptionValue  ?? $"Manage the {pagetypename} of {title} dynamically";

            pageBuilder.Parent.Data = parentList;
            pageBuilder.Child.Data = childList ?? new List<TChild>();

            return pageBuilder;
        }
          
    }

}
