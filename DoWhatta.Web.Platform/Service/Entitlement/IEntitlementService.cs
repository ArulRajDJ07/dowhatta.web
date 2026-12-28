using DoWhatta.Platform.DTO;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Platform.Service.Models;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Session;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.Entitlement
{
    public interface IEntitlementService
    {
        Task<List<ProductResponse>> GetAllProductbyOrganization(int OrganizationId);
        Task<List<ProductFeatureResponse>> GetAllFeaturebyProduct(int ProductId);
        Task<List<FeaturePageResponse>> GetAllPagebyFeature(int FeatureId);
        Task<List<PageSectionResponse>> GetAllSectionbyPage(int PageId);
        Task<List<PageSectionsResponceDTO>> GetAllSectionWithHiggsField(int PageId);

        Task<PageSectionsResponceDTO> GetSectionDetails(int PageSectionId);
        Task<List<PageFieldResponse>> GetAllFieldbySection(int SectionId);
        Task<List<HiggsField>> GetAllHiggsFieldbySection(int SectionId);
        Task<FeaturePageResponse> GetPageDetails(int PageId, int FeatureId);
        Task<bool> SaveField(PageSectionsResponceDTO CreateFields);

        Task<ResponseBase<T>>PostWorkflowAsync<T>(string url, string payloadJson) where T : class;
        Task<List<Dictionary<string, object>>> GetWorkflowAsync(string url);
        Task<NavMenu>GetProductNavigation(int ProductId);

        Task<ResponseBase<ProductResponse>> UpdateProductWorkflow(int productId, string workflowJson);
        Task<ResponseBase<ProductFeatureResponse>> UpdateFeatureWorkflow(int featureId, string workflowJson);
        Task<ResponseBase<FeaturePageResponse>> UpdatePageWorkflow(int pageId, string workflowJson);
        Task<ResponseBase<PageSectionResponse>> UpdateSectionWorkflow(int sectionId, string workflowJson);

        // Studio publishing (api/studio/publishing): run the checks, then store a new snapshot version.
        Task<PublishCheckResultDto> ValidatePublishAsync(int productId);
        Task<PublishOutcome> PublishProductAsync(int productId);

        // License checks moved to ILicenseClient (anonymous call, runs before sign-in).
        Task<ProductResponse> GetProductByIdAsync(int organizationId, int productId);
    }
}
