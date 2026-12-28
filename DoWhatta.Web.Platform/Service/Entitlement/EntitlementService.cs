using C365Connector.Web.Service.AdminService.Client;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.Service.Client;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Platform.Service.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Exceptions;
using Higgs.Blazor.Foundation.Http;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static C365Connector.Web.Service.AdminService.Client.DoWhattaEndpoints.Platform;
using static System.Collections.Specialized.BitVector32;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace DoWhatta.Web.Platform.Service.Entitlement
{
    public class EntitlementService(IHttpServiceClient _doWhattaClient,
                                  DoWhattaAPISetting _doWhattaAPISetting) : IEntitlementService
    {
        public async Task<List<ProductFeatureResponse>> GetAllFeaturebyProduct(int ProductId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Feature.GetAllFeatureByProduct,ProductId);

            // Calling API
            var response = await _doWhattaClient.GetAllAsync<List<ProductFeatureResponse>>(_doWhattaAPISetting.BaseUrl + url);

            return response.Data;
        }

       

        public async Task<List<ProductResponse>> GetAllProductbyOrganization(int OrganizationId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Product.GetAllProductsByOrganization, OrganizationId);

            // Calling API
            var response = await _doWhattaClient.GetAllAsync<List<ProductResponse>>(_doWhattaAPISetting.BaseUrl + url);

            return response.Data;
        }

        public async Task<List<FeaturePageResponse>> GetAllPagebyFeature(int FeatureId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Page.GetAllPageByFeature, FeatureId);

            // Calling API
            var response = await _doWhattaClient.GetAllAsync<List<FeaturePageResponse>>(_doWhattaAPISetting.BaseUrl + url);

            return response.Data;
        }

        public async Task<List<PageSectionResponse>> GetAllSectionbyPage(int PageId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Sections.GetAllSectionByPage, PageId);
            // Calling API
            var response = await _doWhattaClient.GetAllAsync<List<PageSectionResponse>>(_doWhattaAPISetting.BaseUrl + url);

           
            if (response?.Data == null || response.Data.Count == 0)
                return [];

            var sectionTasks = response.Data.Select(async section =>
            {
                section.Fields = await GetAllFieldbySection(section.Id) ?? [];
                return section;
            });

            var sectionsWithFields = await Task.WhenAll(sectionTasks);

            return sectionsWithFields.ToList();
        }

      

        public async Task<PageSectionsResponceDTO> GetSectionDetails(int PageSectionId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Sections.GetSectionDetails, PageSectionId);
            // Calling API
            var response = await _doWhattaClient.GetAllAsync<PageSectionResponse>(_doWhattaAPISetting.BaseUrl + url);

            if (response?.Data == null)
                return null;

            // Map single section response to DTO
            var section = response.Data;
            var apiFields = await GetAllFieldbySection(section.Id) ?? [];
            var dto = MapSection(section);
            dto.Fields = apiFields.Select(MapFieldToHiggs).ToList();

            return dto;
        }

        public async Task<List<PageSectionsResponceDTO>> GetAllSectionWithHiggsField(int pageId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Sections.GetAllSectionByPage, pageId);

            var apiResponse = await _doWhattaClient.GetAllAsync<List<PageSectionResponse>>(_doWhattaAPISetting.BaseUrl + url);

            if (apiResponse?.Data == null || apiResponse.Data.Count == 0)
                return [];

            var sectionTasks = apiResponse.Data.Select(async section =>
            {
                var apiFields = await GetAllFieldbySection(section.Id) ?? [];
                var dto = MapSection(section);

                dto.Fields = apiFields.Select(MapFieldToHiggs).ToList();

                return dto;
            });

            var results = await Task.WhenAll(sectionTasks);
            return results.ToList();
        }

        private PageSectionsResponceDTO MapSection(PageSectionResponse src)
        {
            return new PageSectionsResponceDTO
            {
                PageSectionId = src.PageSectionId,
                FeaturePageId = src.FeaturePageId,
                PageTitle = src.PageTitle,
                EntityName = src.EntityName,
                Description = src.Description,
                DisplayOrder = src.DisplayOrder,
                IsVisible = src.IsVisible,
                LayoutTemplate = src.LayoutTemplate,
                IsPublic = src.IsPublic,
                IsActive = src.IsActive,
                WorkflowJson = src.WorkflowJson,
                SaveConfigJson = src.SaveConfigJson,
                FeaturePage = src.FeaturePage
            };
        }

        private HiggsField MapFieldToHiggs(PageFieldResponse field)
        {
            return new HiggsField
            {
                PageFieldId = field.PageFieldId,
                FieldName = field.FieldName,
                EntityFieldName = field.EntityFieldName,
                DisplayName = !string.IsNullOrWhiteSpace(field.Placeholder) ? field.Placeholder : field.FieldName,
                FieldType = (HiggsFieldType)field.FieldType,
                Placeholder = field.Placeholder,
                Tooltip = field.Tooltip,
                Value = field.Value,
                DisplayOrder = field.DisplayOrder,
                IsRequired = field.IsRequired,
                IsVisible = field.IsVisible,
                IsReadOnly = field.IsReadOnly,
                OptionsJson = field.OptionsJson,
                DataLookupJson = field.OptionsJson
            };
        }



        public async Task<List<PageFieldResponse>> GetAllFieldbySection(int SectionId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Fields.GetAllFieldseBySections, SectionId);

            // Calling API
            var response = await _doWhattaClient.GetAllAsync<List<PageFieldResponse>>(_doWhattaAPISetting.BaseUrl + url);
            return response.Data;
        }

        public async Task<List<HiggsField>> GetAllHiggsFieldbySection(int SectionId)
        {
            List<HiggsField> HiggFieldsList = new List<HiggsField>();
            var apiFields = await GetAllFieldbySection(SectionId) ?? [];
            HiggFieldsList = apiFields.Select(MapFieldToHiggs).ToList();
            return HiggFieldsList;
        }

        public async Task<NavMenu> GetProductNavigation(int ProductId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.ProductNavigation.GetProductNavigation, ProductId);
            var response = await _doWhattaClient.GetAllAsync<NavMenu>(_doWhattaAPISetting.BaseUrl + url);
            return response.Data;
        }

        public async Task<FeaturePageResponse> GetPageDetails(int pageId, int featureId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Page.GetPageDetails, pageId , featureId);
            var response = await _doWhattaClient.GetAllAsync<FeaturePageResponse>(_doWhattaAPISetting.BaseUrl + url);

            var page = response.Data;
            if (page == null)
                return null;

            // Fetch all sections in parallel
            var sections = await GetAllSectionbyPage(page.Id);
            if (sections == null || sections.Count == 0)
            {
                page.Sections = [];
                return page;
            }

            // Fetch fields for each section concurrently
            var fieldTasks = sections.Select(async section =>
            {
                section.Fields = await GetAllFieldbySection(section.Id) ?? [];
                return section;
            });

            page.Sections = (await Task.WhenAll(fieldTasks)).ToList();
            return page;
        }

        public Task<bool> SaveField(PageSectionsResponceDTO CreateFields)
        {
            throw new NotImplementedException();
        }

        public async Task<ResponseBase<T>> PostWorkflowAsync<T>(string url, string payloadJson) where T : class
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentNullException(nameof(url));

            var finalUrl = _doWhattaAPISetting.BaseUrl + url;

            var responseBase = await _doWhattaClient.PostDataAsync<T>(finalUrl, payloadJson);

            return responseBase;
        }

        public async Task<ResponseBase<T>> PutWorkflowAsync<T>(string url, string payloadJson) where T : class
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentNullException(nameof(url));

            var finalUrl = _doWhattaAPISetting.BaseUrl + url;

            var responseBase = await _doWhattaClient.PutAsync<T>(finalUrl, payloadJson);

            return responseBase;
        }

        public async Task<List<Dictionary<string, object>>> GetWorkflowAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentNullException(nameof(url));

            var finalUrl = _doWhattaAPISetting.BaseUrl + url;

            string jsonContent = null;

            try
            {
                var response = await _doWhattaClient.GetAllAsync<Dictionary<string, object>>(finalUrl);
                
                if (!string.IsNullOrWhiteSpace(response.ContentString))
                {
                    jsonContent = response.ContentString;
                }
                else if (response.Data != null)
                {
                    jsonContent = JsonSerializer.Serialize(response.Data);
                }
            }
            catch
            {
                return new List<Dictionary<string, object>>();
            }

            if (string.IsNullOrWhiteSpace(jsonContent))
                return new List<Dictionary<string, object>>();

            try
            {
                var jsonDoc = JsonDocument.Parse(jsonContent);
                var result = new List<Dictionary<string, object>>();
                
                if (jsonDoc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in jsonDoc.RootElement.EnumerateArray())
                    {
                        var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        foreach (var prop in item.EnumerateObject())
                        {
                            if (!dict.ContainsKey(prop.Name))
                            {
                                dict[prop.Name] = ExtractJsonValue(prop.Value);
                            }
                        }
                        result.Add(dict);
                    }
                }
                else if (jsonDoc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    foreach (var prop in jsonDoc.RootElement.EnumerateObject())
                    {
                        if (!dict.ContainsKey(prop.Name))
                        {
                            dict[prop.Name] = ExtractJsonValue(prop.Value);
                        }
                    }
                    result.Add(dict);
                }
                
                return result;
            }
            catch (System.Text.Json.JsonException)
            {
                return new List<Dictionary<string, object>>();
            }
        }

        private object ExtractJsonValue(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString() ?? string.Empty,
                JsonValueKind.Number => element.TryGetInt32(out var intVal) ? intVal : 
                                       element.TryGetInt64(out var longVal) ? longVal : 
                                       element.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => element.Clone()
            };
        }

        public async Task<ResponseBase<ProductResponse>> UpdateProductWorkflow(int productId, string workflowJson)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Product.UpdateProduct, productId);
            var payload = new { WorkflowJson = workflowJson };
            var payloadJson = JsonSerializer.Serialize(payload);
            return await _doWhattaClient.PostDataAsync<ProductResponse>(_doWhattaAPISetting.BaseUrl + url, payloadJson);
        }

        public async Task<ResponseBase<ProductFeatureResponse>> UpdateFeatureWorkflow(int featureId, string workflowJson)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Feature.UpdateFeature, featureId);
            var payload = new { WorkflowJson = workflowJson };
            var payloadJson = JsonSerializer.Serialize(payload);
            return await _doWhattaClient.PostDataAsync<ProductFeatureResponse>(_doWhattaAPISetting.BaseUrl + url, payloadJson);
        }

        public async Task<ResponseBase<FeaturePageResponse>> UpdatePageWorkflow(int pageId, string workflowJson)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Page.UpdatePage, pageId);
            var payload = new { WorkflowJson = workflowJson };
            var payloadJson = JsonSerializer.Serialize(payload);
            return await _doWhattaClient.PostDataAsync<FeaturePageResponse>(_doWhattaAPISetting.BaseUrl + url, payloadJson);
        }

        public async Task<ResponseBase<PageSectionResponse>> UpdateSectionWorkflow(int sectionId, string workflowJson)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Sections.UpdateSection, sectionId);
            var payload = new { WorkflowJson = workflowJson };
            var payloadJson = JsonSerializer.Serialize(payload);
            return await _doWhattaClient.PostDataAsync<PageSectionResponse>(_doWhattaAPISetting.BaseUrl + url, payloadJson);
        }

        private static readonly JsonSerializerOptions PublishJson = new() { PropertyNameCaseInsensitive = true };

        // BaseUrl ends with ".../api/platform/"; publishing is served from ".../api/studio/".
        private string StudioUrl(string relative)
        {
            var baseUrl = _doWhattaAPISetting.BaseUrl ?? string.Empty;
            var i = baseUrl.LastIndexOf("api/platform", StringComparison.OrdinalIgnoreCase);
            var root = i >= 0 ? baseUrl.Substring(0, i) + "api/studio/" : baseUrl.TrimEnd('/') + "/api/studio/";
            return root + relative;
        }

        public async Task<PublishCheckResultDto> ValidatePublishAsync(int productId)
        {
            var url = StudioUrl(string.Format(DoWhattaEndpoints.Platform.Publishing.Validate, productId));
            var response = await _doWhattaClient.GetAllAsync<PublishCheckResultDto>(url);
            if (response?.IsSuccessful == true && response.Data != null) return response.Data;

            throw new InvalidOperationException(response?.ToError()
                ?? $"Publish checks failed (HTTP {response?.ResponseCode}).");
        }

        public async Task<PublishOutcome> PublishProductAsync(int productId)
        {
            var url = StudioUrl(string.Format(DoWhattaEndpoints.Platform.Publishing.Publish, productId));
            var response = await _doWhattaClient.PostDataAsync<PublishedSnapshotDto>(url);

            if (response == null) return new PublishOutcome { Error = "No response from the API." };
            if (response.IsSuccessful && response.Data != null) return new PublishOutcome { Snapshot = response.Data };

            // 400 carries the validation result that blocked the publish.
            if (response.ResponseCode == 400 && !string.IsNullOrWhiteSpace(response.ContentString))
            {
                try
                {
                    var blocked = JsonSerializer.Deserialize<PublishCheckResultDto>(response.ContentString, PublishJson);
                    if (blocked != null && blocked.Errors.Count > 0) return new PublishOutcome { Blocked = blocked };
                }
                catch (System.Text.Json.JsonException) { }
            }

            return new PublishOutcome { Error = response.ToError() ?? $"Publish failed (HTTP {response.ResponseCode})." };
        }

        public async Task<ProductResponse> GetProductByIdAsync(int organizationId, int productId)
        {
            var url = string.Format(DoWhattaEndpoints.Platform.Product.GetProductInfo, organizationId, productId);
            var response = await _doWhattaClient.GetAllAsync<ProductResponse>(_doWhattaAPISetting.BaseUrl + url);
            return response?.Data;
        }


    }
}
