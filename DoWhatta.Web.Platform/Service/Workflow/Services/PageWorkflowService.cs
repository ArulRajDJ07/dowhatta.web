using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Workflow.Providers;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Services
{
    public class PageWorkflowService : IPageWorkflowService
    {
        private readonly IHiggsWorkflowEngine _engine;
        private readonly IWorkflowDefinitionProvider _definitionProvider;
        private readonly IEntitlementService _entitlementService;

        public PageWorkflowService(
            IHiggsWorkflowEngine engine, 
            IWorkflowDefinitionProvider definitionProvider,
            IEntitlementService entitlementService)
        {
            _engine = engine;
            _definitionProvider = definitionProvider;
            _entitlementService = entitlementService;
        }

        public async Task RunSaveWorkflow(PageSectionsResponceDTO section, FeaturePageResponse? selectedPage = null)
        
        {
            if (section == null) throw new ArgumentNullException(nameof(section));

            var definition = new WorkflowDefinition
            {
                Events = new Dictionary<string, List<WorkflowAction>>
                {
                    ["OnSave"] = new List<WorkflowAction>
                    {
                        new WorkflowAction
                        {
                            ActionType = "Save",
                            Parameters = new Dictionary<string, object>()
                        }
                    }
                }
            };

            var ctx = new WorkflowContext<FeaturePageResponse, PageSectionsResponceDTO, HiggsField>
            {
                Selected = selectedPage,
                Parent = section,
                Children = section.Fields,
                Workflow = definition,
                WorkflowJson = section.WorkflowJson,
                SaveConfigJson = section.SaveConfigJson,
                TriggerEvent = new WorkflowEvent { EventType = "OnSave" }
            };

            await _engine.RunAsync(ctx);
        }

        public async Task RunLoadWorkflow(PageSectionsResponceDTO section, FeaturePageResponse? selectedPage = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));

            var definition = await _definitionProvider.GetWorkflowDefinitionAsync(section);

            var ctx = new WorkflowContext<FeaturePageResponse, PageSectionsResponceDTO, HiggsField>
            {
                Selected = selectedPage,
                Parent = section,
                Children = section.Fields,
                Workflow = definition,
                WorkflowJson = section.WorkflowJson,
                SaveConfigJson = section.SaveConfigJson,
                TriggerEvent = new WorkflowEvent { EventType = "OnLoad" }
            };

            await _engine.RunAsync(ctx);
        }

        public async Task RunCustomWorkflow(PageSectionsResponceDTO section, string eventType, FeaturePageResponse? selectedPage = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (string.IsNullOrWhiteSpace(eventType)) throw new ArgumentNullException(nameof(eventType));

            var definition = new WorkflowDefinition
            {
                Events = new Dictionary<string, List<WorkflowAction>>
                {
                    [eventType] = new List<WorkflowAction>
                    {
                        new WorkflowAction
                        {
                            ActionType = "Custom",
                            Parameters = new Dictionary<string, object>
                            {
                                ["eventType"] = eventType
                            }
                        }
                    }
                }
            };

            var ctx = new WorkflowContext<FeaturePageResponse, PageSectionsResponceDTO, HiggsField>
            {
                Selected = selectedPage,
                Parent = section,
                Children = section.Fields,
                Workflow = definition,
                WorkflowJson = section.WorkflowJson,
                SaveConfigJson = section.SaveConfigJson,
                TriggerEvent = new WorkflowEvent { EventType = eventType }
            };

            await _engine.RunAsync(ctx);
        }

        public async Task SavePageWorkflowConfig(FeaturePageResponse page, string workflowJson)
        {
            await SaveWorkflowConfig(page, workflowJson);
        }

        public async Task SaveFeatureWorkflowConfig(ProductFeatureResponse feature, string workflowJson)
        {
            await SaveWorkflowConfig(feature, workflowJson);
        }

        public async Task SaveProductWorkflowConfig(ProductResponse product, string workflowJson)
        {
            await SaveWorkflowConfig(product, workflowJson);
        }

        public async Task SaveSectionWorkflowConfig(PageSectionsResponceDTO section, string workflowJson)
        {
            await SaveWorkflowConfig(section, workflowJson);
        }

        private async Task SaveWorkflowConfig(object parent, string workflowJson)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (string.IsNullOrWhiteSpace(workflowJson)) throw new ArgumentNullException(nameof(workflowJson));

            var definition = await _definitionProvider.GetWorkflowDefinitionFromJsonAsync(workflowJson);

            if (definition?.Events == null || !definition.Events.ContainsKey("OnSave"))
            {
                throw new InvalidOperationException("Workflow JSON must contain an OnSave event with saveworkflowconfig action");
            }

            // Filter OnSave event to ONLY include saveworkflowconfig action
            var filteredDefinition = new WorkflowDefinition
            {
                Stage = definition.Stage,
                Events = new Dictionary<string, List<WorkflowAction>>(),
                RouteRules = definition.RouteRules,
                AssignmentRules = definition.AssignmentRules
            };

            // Only include saveworkflowconfig action from OnSave event
            var saveConfigAction = definition.Events["OnSave"]
                .FirstOrDefault(a => string.Equals(a.ActionType, "saveworkflowconfig", StringComparison.OrdinalIgnoreCase));

            if (saveConfigAction == null)
            {
                throw new InvalidOperationException("Workflow JSON OnSave event must contain a saveworkflowconfig action");
            }

            filteredDefinition.Events["OnSave"] = new List<WorkflowAction> { saveConfigAction };

            var ctx = new WorkflowContext<object, object, object>
            {
                Parent = parent,
                Workflow = filteredDefinition,
                WorkflowJson = workflowJson,
                TriggerEvent = new WorkflowEvent { EventType = "OnSave" }
            };

            await _engine.RunAsync(ctx);

            // Check if the save was successful
            if (!ctx.Items.TryGetValue("SaveWorkflowConfigSuccess", out var successObj) || 
                successObj is not bool success || 
                !success)
            {
                throw new InvalidOperationException("SaveWorkflowConfig failed: Handler did not report success");
            }
        }

        public async Task<List<PageSectionsResponceDTO>> RenderPageWorkflow(string nodeId, string nodeType, string? workflowJson, bool isCreationMode = false)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                throw new ArgumentNullException(nameof(nodeId));

            var sections = new List<PageSectionsResponceDTO>();

            if (string.IsNullOrWhiteSpace(workflowJson))
                return sections;

            try
            {
                var mockSection = new PageSectionsResponceDTO
                {
                    PageSectionId = int.TryParse(nodeId, out var sectionId) ? sectionId : 0,
                    PageTitle = $"{nodeType} {nodeId}",
                    Fields = new List<HiggsField>()
                };

                var workflowDef = await _definitionProvider.GetWorkflowDefinitionFromJsonAsync(workflowJson);

                if (workflowDef?.Events == null)
                    return sections;

                // Filter the workflow definition to only include the appropriate action type
                var filteredWorkflowDef = FilterWorkflowForMode(workflowDef, isCreationMode);

                var ctx = new WorkflowContext<object, PageSectionsResponceDTO, HiggsField>
                {
                    Parent = mockSection,
                    Children = mockSection.Fields,
                    Workflow = filteredWorkflowDef,
                    WorkflowJson = workflowJson
                };

                // Execute through OnLoad or OnRender event - this will trigger OnRenderHandler
                if (filteredWorkflowDef.Events.ContainsKey("OnLoad"))
                {
                    ctx.TriggerEvent = new WorkflowEvent { EventType = "OnLoad" };
                    await _engine.RunAsync(ctx);
                }
                else if (filteredWorkflowDef.Events.ContainsKey("OnRender"))
                {
                    ctx.TriggerEvent = new WorkflowEvent { EventType = "OnRender" };
                    await _engine.RunAsync(ctx);
                }
                else
                {
                    return sections;
                }

                // Retrieve rendered sections from context (stored by OnRenderHandler)
                if (ctx.Items.TryGetValue("RenderedSections", out var renderedObj))
                {
                    sections.AddRange(ConvertToSectionsList(renderedObj));
                }
                else if (ctx.Items.TryGetValue("EntityMeta", out var entityMetaObj))
                {
                    sections.AddRange(ConvertToSectionsList(entityMetaObj));
                }

                return sections;
            }
            catch
            {
                return sections;
            }
        }

        private WorkflowDefinition FilterWorkflowForMode(WorkflowDefinition workflowDef, bool isCreationMode)
        {
            var filteredDef = new WorkflowDefinition
            {
                Stage = workflowDef.Stage,
                Events = new Dictionary<string, List<WorkflowAction>>(),
                RouteRules = workflowDef.RouteRules,
                AssignmentRules = workflowDef.AssignmentRules
            };

            foreach (var eventEntry in workflowDef.Events)
            {
                var filteredActions = new List<WorkflowAction>();

                foreach (var action in eventEntry.Value)
                {
                    var actionType = action.ActionType?.ToLowerInvariant();

                    // Filter based on mode
                    if (isCreationMode)
                    {
                        // In creation mode, only include AddChildRender and non-render actions
                        if (actionType == "addchildrender" || 
                            (actionType != "onrender" && actionType != "addchildrender"))
                        {
                            filteredActions.Add(action);
                        }
                    }
                    else
                    {
                        // In edit mode, only include onrender and non-render actions
                        if (actionType == "onrender" || 
                            (actionType != "onrender" && actionType != "addchildrender"))
                        {
                            filteredActions.Add(action);
                        }
                    }
                }

                if (filteredActions.Any())
                {
                    filteredDef.Events[eventEntry.Key] = filteredActions;
                }
            }

            return filteredDef;
        }

        private List<PageSectionsResponceDTO> ConvertToSectionsList(object? data)
        {
            if (data == null)
                return new List<PageSectionsResponceDTO>();

            // Case 1: Already a PageSectionsResponceDTO (from OnRenderHandler)
            if (data is PageSectionsResponceDTO singleSection)
            {
                return new List<PageSectionsResponceDTO> { singleSection };
            }

            // Case 2: List of PageSectionsResponceDTO
            if (data is List<PageSectionsResponceDTO> sectionsList)
            {
                return sectionsList;
            }

            // Case 3: List<Dictionary<string, object>> from CallApiHandler
            if (data is List<Dictionary<string, object>> dictList)
            {
                var result = new List<PageSectionsResponceDTO>();
                
                foreach (var dict in dictList)
                {
                    try
                    {
                        var jsonString = JsonSerializer.Serialize(dict);
                        var section = JsonSerializer.Deserialize<PageSectionsResponceDTO>(
                            jsonString, 
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        
                        if (section != null)
                            result.Add(section);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to convert dictionary to PageSectionsResponceDTO: {ex.Message}");
                    }
                }
                
                return result;
            }

            // Case 4: Single Dictionary<string, object>
            if (data is Dictionary<string, object> singleDict)
            {
                try
                {
                    var jsonString = JsonSerializer.Serialize(singleDict);
                    var section = JsonSerializer.Deserialize<PageSectionsResponceDTO>(
                        jsonString,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    
                    if (section != null)
                        return new List<PageSectionsResponceDTO> { section };
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to convert dictionary to PageSectionsResponceDTO: {ex.Message}");
                }
            }

            return new List<PageSectionsResponceDTO>();
        }
    
    }
}
