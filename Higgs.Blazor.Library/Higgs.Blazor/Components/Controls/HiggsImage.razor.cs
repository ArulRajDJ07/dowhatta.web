using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Text;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsImage : HiggsComponentWithChildren
    {
        #region Size Properties


        [Parameter] 
        public string? Height { get; set; }
        [Parameter] 
        public string? Width { get; set; }
        [Parameter] 
        public string? MinHeight { get; set; }
        [Parameter] 
        public string? MaxHeight { get; set; }
        [Parameter]
        public string? AspectRatio { get; set; }
        #endregion

        #region Overlay Properties (Optional)

        [Parameter]
        public bool Overlay { get; set; } = false;
        [Parameter] 
        public string OverlayColor { get; set; } = "0,0,0";
        [Parameter] 
        public double OverlayOpacity { get; set; } = 0.65;
        #endregion

        #region Image Behavior
        [Parameter] 
        public string Loading { get; set; } = "lazy";
        #endregion

        #region CSS Class Resolution
        protected override string GetComponentCssClass()
        {
            if (NoCssClass)
                return string.Empty;

            var css = CSSClass.Create("");

            if (ImageType == ImageRender.Background)
                css.Add("imageblock__content");

            if (Postion == Position.Left)
                css.Add("pos-left");

            if (Postion == Position.Right)
                css.Add("pos-right");

            return css.ToString();
        }
        #endregion

        #region Style Builders
        protected string BackgroundStyle
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ImageSource))
                    return string.Empty;

                if (ImageSource.TrimStart().StartsWith("background", StringComparison.OrdinalIgnoreCase))
                    return $"{ImageSource}; background-position:center; background-size:cover; background-repeat:no-repeat;";

                return $"background:url('{ImageSource}') center/cover no-repeat;";
            }
        }

        protected string OverlayStyle =>
            $"background:rgba({OverlayColor},{OverlayOpacity});";

        protected string SizeStyle
        {
            get
            {
                var sb = new StringBuilder();

                if (!string.IsNullOrWhiteSpace(Height))
                    sb.Append($"height:{Height};");

                if (!string.IsNullOrWhiteSpace(Width))
                    sb.Append($"width:{Width};");

                if (!string.IsNullOrWhiteSpace(MinHeight))
                    sb.Append($"min-height:{MinHeight};");

                if (!string.IsNullOrWhiteSpace(MaxHeight))
                    sb.Append($"max-height:{MaxHeight};");

                if (!string.IsNullOrWhiteSpace(AspectRatio))
                    sb.Append($"aspect-ratio:{AspectRatio.Replace(":", "/")};");

                return sb.ToString();
            }
        }
        #endregion

        #region Accessibility
        protected string Alt =>
            ImageType == ImageRender.Logo ? "logo" : "image";
        #endregion
    }
}
