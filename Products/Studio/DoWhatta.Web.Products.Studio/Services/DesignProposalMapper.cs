using DoWhatta.Web.Platform.Service.DesignChat;
using DoWhatta.Web.Products.Studio.Models;

namespace DoWhatta.Web.Products.Studio.Services;

/// <summary>
/// Lays the changes proposed by Design by AI over a product so the existing canvas can draw them.
/// The product passed in is never changed: the result is a copy, and every proposed node is marked IsPending.
/// Items that are not features, pages, sections or fields (menus, role access, workflows) are returned in Others.
/// </summary>
public static class DesignProposalMapper
{
    public const string PendingPrefix = "pending-";

    public class Result
    {
        public HierarchyProduct Product { get; set; } = new();
        /// <summary>Proposed changes that do not appear as cards in the tree.</summary>
        public List<DesignChatItem> Others { get; set; } = new();
        /// <summary>Items that name a parent the product does not have.</summary>
        public List<DesignChatItem> Unplaced { get; set; } = new();
    }

    public static string PendingId(DesignChatItem item) => PendingPrefix + item.Ref;

    public static Result Apply(HierarchyProduct product, DesignChatProposal? proposal)
    {
        var copy = Clone(product);
        var result = new Result { Product = copy };
        if (proposal == null) return result;

        var byRef = new Dictionary<string, object>();
        var order = proposal.Items.OrderBy(i => i.Sequence).ToList();

        foreach (var item in order)
        {
            var id = PendingPrefix + item.Ref;
            switch (item.Kind)
            {
                case "AddFeature":
                    var feature = new HierarchyFeature
                    {
                        Id = id, ProductId = copy.Id, FeatureName = item.DisplayName, IsPending = true,
                        FeatureOrder = (copy.Features?.Count ?? 0) + 1, Pages = new()
                    };
                    (copy.Features ??= new()).Add(feature);
                    byRef[item.Ref] = feature;
                    break;

                case "AddPage":
                    var featureParent = FindParent<HierarchyFeature>(copy, item.Parent, byRef,
                        r => r.Features, f => f.Id);
                    if (featureParent == null) { result.Unplaced.Add(item); break; }
                    var page = new HierarchyPage
                    {
                        Id = id, FeatureId = featureParent.Id, PageTitle = item.DisplayName, IsPending = true,
                        DisplayOrder = (featureParent.Pages?.Count ?? 0) + 1, Sections = new()
                    };
                    (featureParent.Pages ??= new()).Add(page);
                    byRef[item.Ref] = page;
                    break;

                case "AddSection":
                    var pageParent = FindParent<HierarchyPage>(copy, item.Parent, byRef,
                        r => r.Features?.SelectMany(f => f.Pages ?? new()), p => p.Id);
                    if (pageParent == null) { result.Unplaced.Add(item); break; }
                    var section = new HierarchySection
                    {
                        Id = id, PageId = pageParent.Id, PageTitle = item.DisplayName, IsPending = true,
                        DisplayOrder = (pageParent.Sections?.Count ?? 0) + 1, Fields = new()
                    };
                    (pageParent.Sections ??= new()).Add(section);
                    byRef[item.Ref] = section;
                    break;

                case "AddField":
                    var sectionParent = FindParent<HierarchySection>(copy, item.Parent, byRef,
                        r => r.Features?.SelectMany(f => f.Pages ?? new()).SelectMany(p => p.Sections ?? new()), s => s.Id);
                    if (sectionParent == null) { result.Unplaced.Add(item); break; }
                    (sectionParent.Fields ??= new()).Add(new HierarchyField
                    {
                        Id = id, PageSectionId = sectionParent.Id, FieldName = item.DisplayName, IsPending = true,
                        FieldType = FieldTypeOf(item), DisplayOrder = (sectionParent.Fields?.Count ?? 0) + 1
                    });
                    break;

                default:
                    result.Others.Add(item);
                    break;
            }
        }
        return result;
    }

    /// <summary>The proposal without the item and everything that sits under it.</summary>
    public static DesignChatProposal Without(DesignChatProposal proposal, string itemRef)
    {
        var drop = new HashSet<string> { itemRef };
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var i in proposal.Items)
                if (!drop.Contains(i.Ref) && i.Parent?.Ref != null && drop.Contains(i.Parent.Ref)) { drop.Add(i.Ref); changed = true; }
        }
        return new DesignChatProposal
        {
            Summary = proposal.Summary,
            Validation = proposal.Validation,
            Items = proposal.Items.Where(i => !drop.Contains(i.Ref)).ToList()
        };
    }

    private static T? FindParent<T>(HierarchyProduct product, DesignChatParent? parent, Dictionary<string, object> byRef,
        Func<HierarchyProduct, IEnumerable<T>?> all, Func<T, string> idOf) where T : class
    {
        if (parent == null) return null;
        if (parent.Ref != null && byRef.TryGetValue(parent.Ref, out var proposed)) return proposed as T;
        if (parent.Id != null)
            return all(product)?.FirstOrDefault(x => idOf(x) == parent.Id.Value.ToString());
        return null;
    }

    private static string FieldTypeOf(DesignChatItem item)
    {
        if (item.Payload is { ValueKind: System.Text.Json.JsonValueKind.Object } p &&
            p.TryGetProperty("fieldType", out var t))
            return t.ToString();
        return "field";
    }

    private static HierarchyProduct Clone(HierarchyProduct p) => new()
    {
        Id = p.Id, Name = p.Name, Code = p.Code, ProductType = p.ProductType, WorkflowConfigJson = p.WorkflowConfigJson,
        Features = p.Features?.Select(f => new HierarchyFeature
        {
            Id = f.Id, ProductId = f.ProductId, FeatureName = f.FeatureName, FeatureCode = f.FeatureCode,
            FeatureOrder = f.FeatureOrder, WorkflowConfigJson = f.WorkflowConfigJson,
            Pages = f.Pages?.Select(pg => new HierarchyPage
            {
                Id = pg.Id, FeatureId = pg.FeatureId, PageTitle = pg.PageTitle, DisplayOrder = pg.DisplayOrder,
                PageType = pg.PageType, WorkflowConfigJson = pg.WorkflowConfigJson,
                Sections = pg.Sections?.Select(s => new HierarchySection
                {
                    Id = s.Id, PageId = s.PageId, PageTitle = s.PageTitle, DisplayOrder = s.DisplayOrder,
                    WorkflowConfigJson = s.WorkflowConfigJson,
                    Fields = s.Fields?.Select(fl => new HierarchyField
                    {
                        Id = fl.Id, PageSectionId = fl.PageSectionId, FieldName = fl.FieldName,
                        FieldType = fl.FieldType, DisplayOrder = fl.DisplayOrder
                    }).ToList()
                }).ToList()
            }).ToList()
        }).ToList()
    };
}
