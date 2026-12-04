using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Higgs.Blazor.Rendering;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsBody : HiggsComponentWithChildren
    {
        private const string DefaultStyle = "margin-top: 51px; margin-bottom: 57px; margin-left:250px;";
       
        public override string Style { get; set; } = DefaultStyle;
        protected override string GetComponentCssClass()
        {
            var classList = CSSClass.Create("main-container")
                                     .Add("body", Expanded);

            return classList.ToString();
        }

        public void Toggle()
        {
            Expanded = !Expanded;

            StateHasChanged();
        }

        [CascadingParameter]
        public HiggsPage Layout { get; set; }
    
        protected string GetStyle()
        {
            if (Layout == null)
            {
                var marginLeft = 250;
                var style = Style;

                if (!string.IsNullOrEmpty(Style))
                {
                    var marginLeftStyle = Style.Split(';').Where(i => i.Split(':')[0].Contains("margin-left")).FirstOrDefault();
                    if (!string.IsNullOrEmpty(marginLeftStyle) && marginLeftStyle.Contains("px"))
                    {
                        marginLeft = int.Parse(marginLeftStyle.Split(':')[1].Trim().Replace("px", "").Split('.')[0].Trim());
                    }
                }

                return $"{Style}; margin-left: {(Expanded ? 0 : marginLeft)}px";
            }
            else
            {
                var style = Style;

                if (!string.IsNullOrEmpty(style))
                {
                    style = style.Replace(DefaultStyle, "");
                }

                return $"{style}";
            }
        }

        [Parameter]
        public bool Expanded { get; set; } = false;
        
        [Parameter]
        public EventCallback<bool> ExpandedChanged { get; set; }

        [Inject]
        NavigationManager NavigationManager { get; set; }
        protected override Task OnInitializedAsync()
        {
            NavigationManager.LocationChanged += OnLocationChanged;

            return base.OnInitializedAsync();
        }

        private void OnLocationChanged(object sender, LocationChangedEventArgs e)
        {
            if (IsJSRuntimeAvailable && Layout != null)
            {
                JSRuntime.InvokeVoidAsync("eval", $"document.getElementById('{GetId()}').scrollTop = 0");
            }
        }
        public override void Dispose()
        {
            NavigationManager.LocationChanged -= OnLocationChanged;

            base.Dispose();
        }
    }
}