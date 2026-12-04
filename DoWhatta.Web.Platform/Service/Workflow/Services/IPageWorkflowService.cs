using System.Collections.Generic;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.Workflow.Services
{
    /// <summary>
    /// Abstraction for UI (Razor) to trigger workflows without
    /// referencing engine details.
    /// 
    /// Handler Mappings:
    /// - RunSaveWorkflow ? SaveHandler
    /// - RunLoadWorkflow ? Actions inside OnLoad event
    /// - RunCustomWorkflow ? CustomHandler
    /// - SavePageWorkflowConfig ? SaveWorkflowConfigHandler
    /// - SaveFeatureWorkflowConfig ? SaveWorkflowConfigHandler
    /// - SaveProductWorkflowConfig ? SaveWorkflowConfigHandler
    /// - SaveSectionWorkflowConfig ? SaveWorkflowConfigHandler
    /// - RenderPageWorkflow ? OnRenderHandler
    /// </summary>
    public interface IPageWorkflowService
    {
        /// <summary>
        /// Triggers the OnSave workflow event for a section.
        /// Executes Save and SaveWorkflowConfig actions.
        /// </summary>
        Task RunSaveWorkflow(PageSectionsResponceDTO section, FeaturePageResponse? selectedPage = null);

        /// <summary>
        /// Triggers the OnLoad workflow event for a section.
        /// Executes initialization actions when a section is loaded.
        /// </summary>
        Task RunLoadWorkflow(PageSectionsResponceDTO section, FeaturePageResponse? selectedPage = null);

        /// <summary>
        /// Triggers a custom workflow event for a section.
        /// </summary>
        Task RunCustomWorkflow(PageSectionsResponceDTO section, string eventType, FeaturePageResponse? selectedPage = null);

        /// <summary>
        /// Saves workflow configuration for a page.
        /// </summary>
        Task SavePageWorkflowConfig(FeaturePageResponse page, string workflowJson);

        /// <summary>
        /// Saves workflow configuration for a feature.
        /// </summary>
        Task SaveFeatureWorkflowConfig(ProductFeatureResponse feature, string workflowJson);

        /// <summary>
        /// Saves workflow configuration for a product.
        /// </summary>
        Task SaveProductWorkflowConfig(ProductResponse product, string workflowJson);

        /// <summary>
        /// Saves workflow configuration for a section.
        /// </summary>
        Task SaveSectionWorkflowConfig(PageSectionsResponceDTO section, string workflowJson);

        /// <summary>
        /// Renders a page workflow by triggering OnRenderHandler through the workflow engine.
        /// Extracts PageSectionId and fetches section metadata with HiggsFields.
        /// </summary>
        /// <param name="nodeId">The node ID to render</param>
        /// <param name="nodeType">The type of node being rendered</param>
        /// <param name="workflowJson">The workflow JSON configuration</param>
        /// <param name="isCreationMode">If true, uses AddChildRender action; if false, uses onrender action</param>
        Task<List<PageSectionsResponceDTO>> RenderPageWorkflow(string nodeId, string nodeType, string? workflowJson, bool isCreationMode = false);
    }
}
