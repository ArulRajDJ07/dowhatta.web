using System;
using System.Collections.Generic;

namespace Higgs.Blazor.Models;

/// <summary>
/// Interface for workflow triggers/events
/// </summary>
public interface IWorkflowTrigger
{
    string Id { get; }
    string Name { get; }
    string Type { get; }
    string Description { get; }
    string Icon { get; }
}

/// <summary>
/// Interface for workflow actions
/// </summary>
public interface IWorkflowAction
{
    string Id { get; }
    string ActionType { get; }
}

/// <summary>
/// Basic implementation of workflow trigger (for Higgs components)
/// Use HiggsWorkflowTrigger to avoid collision with product-specific models
/// </summary>
public class HiggsWorkflowTrigger : IWorkflowTrigger
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "fe-zap";
}

/// <summary>
/// Basic implementation of workflow action (for Higgs components)
/// Use HiggsWorkflowAction to avoid collision with product-specific models
/// </summary>
public class HiggsWorkflowAction : IWorkflowAction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ActionType { get; set; } = string.Empty;
    public Dictionary<string, object> Parameters { get; set; } = new();
}

/// <summary>
/// Template for creating workflow actions
/// </summary>
public class WorkflowActionTemplate
{
    public string ActionType { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "fe-square";
    public string Category { get; set; } = string.Empty;
    public List<string> RequiredParameters { get; set; } = new();
}

/// <summary>
/// Template for creating workflow triggers
/// </summary>
public class WorkflowTriggerTemplate
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "fe-zap";
}
