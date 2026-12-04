namespace Higgs.Blazor.Models;

/// <summary>
/// Event arguments for hierarchy node interactions.
/// </summary>
/// <typeparam name="TNode">The type of hierarchy node.</typeparam>
public class HierarchyNodeEventArgs<TNode> where TNode : IHierarchyNode
{
    public HierarchyNodeEventArgs(TNode node)
    {
        Node = node;
    }

    /// <summary>
    /// The node that triggered the event.
    /// </summary>
    public TNode Node { get; }
}
