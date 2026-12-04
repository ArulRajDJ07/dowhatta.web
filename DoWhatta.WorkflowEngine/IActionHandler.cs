
using System.Threading.Tasks;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Contract for all workflow action handlers.
    /// Handlers themselves live in the application layer (e.g. DoWhatta.Platform).
    /// </summary>
    public interface IActionHandler
    {
        /// <summary>
        /// Logical action type name this handler processes (case-insensitive).
        /// </summary>
        string Type { get; }

        Task HandleAsync<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx);
    }
}
