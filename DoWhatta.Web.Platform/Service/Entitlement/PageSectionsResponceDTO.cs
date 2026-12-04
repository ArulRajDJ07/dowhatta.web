using DoWhatta.Platform.DTO.Features.PageSections.Models;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Entitlement
{
    public  class PageSectionsResponceDTO : PageSectionResponse
    {
        public PageSectionsResponceDTO() 
        { 
        }
        public List<HiggsField> Fields { get; set; } = new();
    }
}
