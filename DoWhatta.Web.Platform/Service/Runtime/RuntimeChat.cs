using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>What the chat panel needs: from GET api/product/chat/config (the product's metadata decides, per role).</summary>
    public sealed record RuntimeChatConfig(bool Enabled, bool Available, string Name, string Welcome, string Placeholder, List<string> Suggestions)
    {
        public static readonly RuntimeChatConfig Off = new(false, false, "", "", "", new List<string>());
    }

    public sealed record RuntimeChatMessage(string Role, string Text);

    /// <summary>A save the assistant prepared. Nothing is saved until the person presses Confirm. The token is for the Confirm call only.</summary>
    public sealed record RuntimeChatPending(string Id, string Tool, string Title, string Action, JsonElement Values, JsonElement Arguments, string Token, string ExpiresAtUtc)
    {
        /// <summary>The values as label/text rows for the preview card, every value shown in full (nothing hidden or cut).</summary>
        public IReadOnlyList<(string Label, string Text)> Rows() => RuntimeChatText.Rows(Values);
    }

    public sealed record RuntimeChatReply(string Status, string Reply, List<RuntimeChatPending>? Pending, int? RetryAfterSeconds);
    public sealed record RuntimeChatConfirmReply(string Status, string Message);

    public interface IRuntimeChat
    {
        /// <summary>The chat settings for this person; Off when the product has no chat, the API doesn't have it, or it can't be reached.</summary>
        Task<RuntimeChatConfig> GetConfigAsync(CancellationToken cancellationToken = default);

        /// <summary>Sends the conversation (text only) and returns the assistant's reply. Never throws: failures come back as a polite reply.</summary>
        Task<RuntimeChatReply> SendAsync(IReadOnlyList<RuntimeChatMessage> history, CancellationToken cancellationToken = default);

        /// <summary>The person pressed Confirm on a preview.</summary>
        Task<RuntimeChatConfirmReply> ConfirmAsync(RuntimeChatPending pending, CancellationToken cancellationToken = default);
    }

    public static class RuntimeChatText
    {
        /// <summary>Label (the property name, spaced) and text for each top-level value of a preview; nested values are shown as compact JSON.</summary>
        public static IReadOnlyList<(string Label, string Text)> Rows(JsonElement values)
        {
            if (values.ValueKind == JsonValueKind.Object)
                return values.EnumerateObject().Select(p => (Spaced(p.Name), Show(p.Value))).ToList();
            if (values.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) return Array.Empty<(string, string)>();
            return new[] { ("Values", Show(values)) };
        }

        private static string Show(JsonElement v) => v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Null => "—",
            JsonValueKind.True => "Yes",
            JsonValueKind.False => "No",
            _ => v.GetRawText()
        };

        /// <summary>"ApartmentName" and "apartment_name" become "Apartment name".</summary>
        public static string Spaced(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ch in name.Replace('_', ' '))
            {
                if (char.IsUpper(ch) && sb.Length > 0 && sb[^1] != ' ' && !char.IsUpper(sb[^1])) sb.Append(' ');
                sb.Append(sb.Length == 0 ? char.ToUpperInvariant(ch) : char.ToLowerInvariant(ch));
            }
            return sb.ToString().Trim();
        }
    }

    /// <summary>Talks to api/product/chat. The model is called by the API, never from the browser.</summary>
    public sealed class RuntimeChat : IRuntimeChat
    {
        public const string Unreachable = "I can't reach the assistant right now. Please try again in a moment.";
        private readonly IProductApiClient _api;
        private RuntimeChatConfig? _config;

        public RuntimeChat(IProductApiClient api) => _api = api;

        public async Task<RuntimeChatConfig> GetConfigAsync(CancellationToken cancellationToken = default)
        {
            if (_config != null) return _config;
            var result = await _api.GetAsync<RuntimeChatConfig>("api/product/chat/config", cancellationToken);
            if (!result.Succeeded || result.Value == null)
            {
                // Signed out or unreachable is asked again next time; "not there" (404) means this API has no chat: remember it.
                if (result.Status == ProductApiStatus.NotFound) _config = RuntimeChatConfig.Off;
                return RuntimeChatConfig.Off;
            }
            _config = result.Value with { Suggestions = result.Value.Suggestions ?? new List<string>() };
            return _config;
        }

        public async Task<RuntimeChatReply> SendAsync(IReadOnlyList<RuntimeChatMessage> history, CancellationToken cancellationToken = default)
        {
            var body = new { messages = history.Select(m => new { role = m.Role, text = m.Text }).ToList() };
            var result = await _api.SendAsync<RuntimeChatReply>(HttpMethod.Post, "api/product/chat/message", body, cancellationToken);
            if (result.Succeeded && result.Value != null) return result.Value with { Pending = result.Value.Pending ?? new() };
            return new RuntimeChatReply("error", result.Status == ProductApiStatus.Unauthorized ? result.Message ?? Unreachable : Unreachable, new(), null);
        }

        public async Task<RuntimeChatConfirmReply> ConfirmAsync(RuntimeChatPending pending, CancellationToken cancellationToken = default)
        {
            var body = new { tool = pending.Tool, arguments = pending.Arguments, token = pending.Token };
            var result = await _api.SendAsync<RuntimeChatConfirmReply>(HttpMethod.Post, "api/product/chat/confirm", body, cancellationToken);
            if (result.Succeeded && result.Value != null) return result.Value;
            return new RuntimeChatConfirmReply("error", result.Message ?? "It could not be saved. Please try again.");
        }
    }
}

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Lets the app shell's header show the chat button and the chat sheet open from it. The chat panel says when the assistant is on for this
    /// person; the header icon asks to open it. The button lives in the header, so it never covers a link, button or status on a page.
    /// </summary>
    public interface IRuntimeChatLauncher
    {
        bool Available { get; }
        bool IsOpen { get; }
        void SetAvailable(bool available);
        void Open();
        void Close();
        event Action? Changed;
    }

    public sealed class RuntimeChatLauncher : IRuntimeChatLauncher
    {
        public bool Available { get; private set; }
        public bool IsOpen { get; private set; }
        public event Action? Changed;
        public void SetAvailable(bool available) { if (Available == available) return; Available = available; if (!available) IsOpen = false; Changed?.Invoke(); }
        public void Open() { if (!Available || IsOpen) return; IsOpen = true; Changed?.Invoke(); }
        public void Close() { if (!IsOpen) return; IsOpen = false; Changed?.Invoke(); }
    }
}
