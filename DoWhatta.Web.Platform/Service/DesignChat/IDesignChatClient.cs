using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.DesignChat
{
    /// <summary>The Design by AI chat. Stateless: the caller sends the history each time. Nothing is saved by Ask.</summary>
    public interface IDesignChatClient
    {
        Task<DesignChatConfig> GetConfigAsync(int productId);
        Task<DesignChatReply> AskAsync(int productId, DesignChatRequest request);
    }
}
