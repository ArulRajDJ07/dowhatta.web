
using System.Threading.Tasks;

namespace DoWhatta.WorkflowEngine
{
    public interface IHiggsWorkflowEngine
    {
        Task RunAsync<TSelected, TParent, TChild>(
            WorkflowContext<TSelected, TParent, TChild> ctx);
    }
}
