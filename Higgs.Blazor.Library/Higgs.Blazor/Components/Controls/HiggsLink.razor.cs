using Higgs.Blazor.Icon;
using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsLink : HiggsComponent
    {

        [Parameter] 
        
        public object? Item { get; set; }

        [Parameter]
        public string Target { get; set; }

        [Parameter]
        public string Icon { get; set; }

        [Parameter]
        public bool Selected { get; set; }

        [Parameter]
        public IconType IconType { get; set; } = IconType.IconOnly;

        [Parameter]
        public HiggsLinkType LinkType { get; set; } = HiggsLinkType.Default;

        [Parameter]
        public HiggsLinkStyle LinkStyle { get; set; } = HiggsLinkStyle.Default;


        [Parameter]
        public string Text { get; set; } = "";

        [Parameter]
        public string Description { get; set; } = "";

        [Parameter]
        public string Href { get; set; } = "";

        [Parameter]
        public HiggsActionType ActionType { get; set; } = HiggsActionType.None;


        [Parameter] 
        public EventCallback<MouseEventArgs> Click { get; set; }
        [Parameter] public EventCallback<(object?, HiggsActionType)> OnActionClick { get; set; }


        private async Task OnActionClickHandler(MouseEventArgs args)
        {
            if (OnActionClick.HasDelegate)
                await OnActionClick.InvokeAsync((Item, ActionType));
        }

        private string GetActionIcon() => ActionType switch
        {
            HiggsActionType.View => "fa fa-angle-right",
            HiggsActionType.Create => FontAwesomeIcons.PlusCircle,
            HiggsActionType.Edit => FontAwesomeIcons.Edit,
            HiggsActionType.Delete => FontAwesomeIcons.Trash,
            _ => ""
        };


        private string GenerateCSSClass()
        {
            var classes = new List<string>();
            switch (LinkType)
            {
                case HiggsLinkType.Default:
                    classes.Add(GetCssClass());
                    break;

                case HiggsLinkType.TabItem:
                    if (Selected)
                        classes.Add("bg-highlight no-click");
                    break;
            }
            switch (LinkStyle)
            {
                case HiggsLinkStyle.TopBorder:

                    break;

                case HiggsLinkStyle.BottomBorder:
                    if (Selected)
                        classes.Add("color-red-dark border-tab border-red-dark no-click");
                    else
                        classes.Add("float-left ");
                    break;

                case HiggsLinkStyle.FullBorder:

                    break;
            }

            return string.Join(" ", classes.Where(c => !string.IsNullOrWhiteSpace(c)));
        }

    }
}
