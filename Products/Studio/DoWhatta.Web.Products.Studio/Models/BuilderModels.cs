namespace DoWhatta.Web.Products.Studio.Models;

public class SelectedNodeInfo
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public NodeType Type { get; set; }
}

public class PendingNodeInfo
{
    public string ParentId { get; set; } = string.Empty;
    public NodeType Type { get; set; }
    public NodeType ParentType { get; set; }
}

public class WorkflowNodeContext
{
    public string NodeId { get; set; } = string.Empty;
    public string NodeTitle { get; set; } = string.Empty;
    public NodeType NodeType { get; set; }
}

public class FormBuilderNodeContext
{
    public string NodeId { get; set; } = string.Empty;
    public string NodeTitle { get; set; } = string.Empty;
    public NodeType NodeType { get; set; }
}

public class TriggerTemplate
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}
