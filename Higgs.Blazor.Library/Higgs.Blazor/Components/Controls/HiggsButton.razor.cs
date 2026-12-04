using Higgs.Blazor.Rendering;
using Higgs.Blazor.Components.Platform.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsButton : HiggsComponentWithChildren
    {
        [Parameter]
        public FormBuilderRenderMode RenderMode { get; set; } = FormBuilderRenderMode.Mobile;

        private string getButtonSize()
        {
            return Size == ButtonSize.Medium ? "md" : "sm";
        }


        [Parameter]
        public string Text { get; set; } = "";

        [Parameter]
        public string Icon { get; set; }

        [Parameter]
        public string Image { get; set; }

        [Parameter]
        public ButtonStyle ButtonStyle { get; set; } = ButtonStyle.Primary;

       

        [Parameter]
        public ButtonType ButtonType { get; set; } = ButtonType.Button;

        [Parameter]
        public ButtonSize Size { get; set; } = ButtonSize.Medium;

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> Click { get; set; }

        [Parameter]
        public bool IsBusy { get; set; }

        [Parameter]
        public string BusyText { get; set; } = "";

        public bool IsDisabled { get => Disabled || IsBusy; }


        bool clicking;
       public async Task OnButtonClick(MouseEventArgs args)
        {          

            try
            {
                clicking = true;

                await Click.InvokeAsync(args);
            }
            finally
            {
                clicking = false;
            }
        }

        protected override string GetComponentCssClass()
        {
            if(!string.IsNullOrEmpty(Class))
            {
                return Class;
            }
            else
            {
                var ButtonClass = CSSClass.Create("btn");

                if (this.ButtonStyle== ButtonStyle.Colored)
                {
                    ButtonClass.Add("btn--primary");
                }

                if (this.ButtonStyle== ButtonStyle.Icon)
                {
                    ButtonClass.Add("btn--primary");
                    ButtonClass.Add("btn--icon");
                }

                switch (this.Size)
                {
                    case ButtonSize.Small:
                        ButtonClass.Add("btn--sm");
                        break;
                    case ButtonSize.large:
                        ButtonClass.Add("btn--lg");
                        break;
                }


                switch (this.Transform)
                {
                    case TextTransform.UpperCase:
                        ButtonClass.Add("type--uppercase");
                        break;
                    case TextTransform.Fade:
                        ButtonClass.Add("type--fade");
                        break;
                    case TextTransform.Bold:
                        ButtonClass.Add("type--bold");
                        break;
                    case TextTransform.Italic:
                        ButtonClass.Add("type--italic");
                        break;
                    case TextTransform.Strikethrough:
                        ButtonClass.Add("type--strikethrough");
                        break;
                    case TextTransform.Fineprint:
                        ButtonClass.Add("type--fine-print");
                        break;
                    case TextTransform.Underline:
                        ButtonClass.Add("type--underline");
                        break;
                }

                return ButtonClass.ToString();
            }
           

        }
    }

   
}
