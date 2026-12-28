using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Http;

namespace DoWhatta.Web.Platform.Service.DesignChat
{
    /// <summary>
    /// Design by AI against the Platform API: api/studio/products/{id}/design-chat/(config|message|accept).
    /// The chat is stateless, so every message carries the whole conversation. Message answers can take a while.
    /// </summary>
    public class HttpDesignChatClient(IHttpServiceClient http, DoWhattaAPISetting settings) : IDesignChatClient
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        // BaseUrl ends with ".../api/platform/"; the chat is served from ".../api/studio/".
        private string Url(int productId, string action)
        {
            var baseUrl = settings.BaseUrl ?? string.Empty;
            var i = baseUrl.LastIndexOf("api/platform", StringComparison.OrdinalIgnoreCase);
            var root = i >= 0 ? baseUrl.Substring(0, i) + "api/studio/" : baseUrl.TrimEnd('/') + "/api/studio/";
            return $"{root}products/{productId}/design-chat/{action}";
        }

        public async Task<DesignChatConfig> GetConfigAsync(int productId)
        {
            var r = await http.GetAllAsync<string>(Url(productId, "config"));
            if (r?.IsSuccessful == true && !string.IsNullOrWhiteSpace(r.ContentString))
                return JsonSerializer.Deserialize<DesignChatConfig>(r.ContentString, Json) ?? new DesignChatConfig();
            return new DesignChatConfig { Available = false };
        }

        public async Task<DesignChatReply> AskAsync(int productId, DesignChatRequest request)
        {
            var r = await http.PostDataAsync<string>(Url(productId, "message"), JsonSerializer.Serialize(request, Json));
            if (r?.IsSuccessful == true && !string.IsNullOrWhiteSpace(r.ContentString))
                return JsonSerializer.Deserialize<DesignChatReply>(r.ContentString, Json) ?? new DesignChatReply { Status = "error" };
            return new DesignChatReply
            {
                Status = r?.ResponseCode is 429 or 503 ? "unavailable" : "error",
                Reply = r?.ResponseCode == 429 ? "That is a lot of messages in an hour. Please wait a little." : string.Empty
            };
        }

        public async Task<DesignChatAcceptOutcome> AcceptAsync(int productId, DesignChatAcceptRequest request)
        {
            var r = await http.PostDataAsync<string>(Url(productId, "accept"), JsonSerializer.Serialize(request, Json));
            if (r == null) return new DesignChatAcceptOutcome { Error = "No response from the API." };
            if (r.IsSuccessful && !string.IsNullOrWhiteSpace(r.ContentString))
            {
                var ok = JsonSerializer.Deserialize<AcceptedBody>(r.ContentString, Json);
                return new DesignChatAcceptOutcome { Accepted = new DesignChatAccepted { CreatedIds = ok?.CreatedIds ?? new(), Created = ok?.Created ?? new() } };
            }
            if (r.ResponseCode == 400 && !string.IsNullOrWhiteSpace(r.ContentString))
            {
                try
                {
                    var bad = JsonSerializer.Deserialize<DesignChatValidation>(r.ContentString, Json);
                    if (bad != null && bad.Errors.Count > 0)
                        return new DesignChatAcceptOutcome { Errors = bad.Errors, Warnings = bad.Warnings };
                }
                catch (JsonException) { }
            }
            return new DesignChatAcceptOutcome { Error = r.ToError() ?? $"Accept failed (HTTP {r.ResponseCode})." };
        }

        private class AcceptedBody
        {
            public Dictionary<string, int>? CreatedIds { get; set; }
            public List<DesignChatCreatedRow>? Created { get; set; }
        }
    }
}
