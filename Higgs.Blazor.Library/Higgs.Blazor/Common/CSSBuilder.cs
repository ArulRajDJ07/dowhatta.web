using Higgs.Blazor.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Common
{
    public class CSSBuilder
    {
        public static CSSClass Background(CSSClass classList, Background Background)
        {

            if (Background == Background.Medium)
            {
                classList.Add("bg--secondary");
            }

            //if (Background == Background.Medium)
            //{
            //    classList.Add("bg--secondary");
            //}

            if (Background == Background.Light)
            {
                classList.Add("");
            }

            if (Background == Background.Primary)
            {
                classList.Add("bg--primary");
            }

            return classList;
        }


        public static CSSClass Allignment(CSSClass classList, Allign Allign)
        {
            if (Allign== Allign.CenterAndJustify)
            {
                classList.Add("align-items-center text-center-xs");
            }

            if (Allign== Allign.Center)
            {
                classList.Add("text-center");
            }

            return classList;
        }

        public static CSSClass PanelBlock(CSSClass classList, PanelType PanelType)
        {
            if (PanelType == PanelType.Highlighter)
            {
                classList.Add("unpad cta cta-2");
            }

            if (PanelType == PanelType.ProcesswithImageBlock)
            {
                classList.Add("imageblock");
            }


            if (PanelType == PanelType.TextBlock )
            {
                classList.Add("section");
            }
                       
            

            if (PanelType == PanelType.Process || PanelType == PanelType.ProcesswithImageBlock)
            {
                classList.Add("switchable");
              
            }
            else
            {
                if (PanelType != PanelType.CoverTextCenter)
                {
                    classList.Add("cover unpad--bottom switchable switchable--switch  ");
                }

               
            }
           
            return classList;
        }

         public static CSSClass ProcessBlock(CSSClass classList, ProcessFeature ProcessFeatureType)
        {

            if (ProcessFeatureType == ProcessFeature.Process4)
            {
                classList.Add("feature-large");
            }

            return classList;
        }
    }

}
