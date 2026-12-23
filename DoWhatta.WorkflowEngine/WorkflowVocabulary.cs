using System;
using System.Collections.Generic;
using System.Linq;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>Where a workflow action is carried out.</summary>
    [Flags]
    public enum WorkflowRunsIn
    {
        None = 0,
        /// <summary>Published app pages (/app/...): the runtime page loader (OnLoad) and saver (OnSave).</summary>
        AppPages = 1,
        /// <summary>Studio's own builder screens, through HiggsWorkflowEngine and its handlers.</summary>
        StudioScreens = 2,
    }

    /// <summary>One action Studio may put in a workflow, and what it needs.</summary>
    public sealed record WorkflowActionInfo(
        string Name,
        string Label,
        string Description,
        string Icon,
        string Category,
        WorkflowRunsIn RunsIn,
        IReadOnlyList<string> Parameters,
        IReadOnlyList<string> Events);

    /// <summary>One event a workflow can react to.</summary>
    public sealed record WorkflowEventInfo(string Name, string Label, string Description, string Icon);

    /// <summary>
    /// The one workflow vocabulary shared by Studio (which writes workflows), the API seeds and the web (which runs
    /// them). Studio offers only what is listed here, so a workflow never holds an action nothing can carry out.
    /// Names are matched without regard to case; older names (actionType "Save", "workflowjson") map to these.
    /// A step is written either v5 style, <c>{"action":"setValue","target":"Session.Phone","value":"..."}</c>,
    /// or Studio style, <c>{"actionType":"setValue","parameters":{"target":"...","value":"..."}}</c>; both run.
    /// </summary>
    public static class WorkflowVocabulary
    {
        public const string OnLoad = "OnLoad";
        public const string OnSave = "OnSave";

        public static readonly IReadOnlyList<WorkflowEventInfo> Events = new[]
        {
            new WorkflowEventInfo(OnLoad, "On Load", "When the page opens: fetch the data its sections show", "fe-zap"),
            new WorkflowEventInfo(OnSave, "On Save", "When the user presses Save: check, send, then decide where to go", "fe-save"),
        };

        private static readonly string[] Load = { OnLoad };
        private static readonly string[] Save = { OnSave };
        private static readonly string[] Both = { OnLoad, OnSave };

        public static readonly IReadOnlyList<WorkflowActionInfo> Actions = new[]
        {
            new WorkflowActionInfo("callApi", "Call API", "Fetch data for a section ({{Route.id}}, {{Today}} and the like fill in)", "fe-database", "Data",
                WorkflowRunsIn.AppPages | WorkflowRunsIn.StudioScreens, new[] { "url", "method", "bindAs" }, Load),
            new WorkflowActionInfo("validatePage", "Validate Page", "Check required fields and field rules; stop if any fails", "fe-check-circle", "Validation",
                WorkflowRunsIn.AppPages, Array.Empty<string>(), Save),
            new WorkflowActionInfo("save", "Save", "Send the page to its save address (the page's save settings)", "fe-save", "Data",
                WorkflowRunsIn.AppPages, Array.Empty<string>(), Save),
            new WorkflowActionInfo("setValue", "Set Value", "Keep a value for later screens, e.g. Session.PhoneNumber = {{Fields.PhoneNumber}}", "fe-edit-2", "Data",
                WorkflowRunsIn.AppPages, new[] { "target", "value" }, Save),
            new WorkflowActionInfo("showMessage", "Show Message", "Show a message on the page", "fe-message-circle", "UI",
                WorkflowRunsIn.AppPages, new[] { "value" }, Save),
            new WorkflowActionInfo("evaluateRouting", "Evaluate Routing", "Go to the page named by the first route rule that holds", "fe-git-branch", "Navigation",
                WorkflowRunsIn.AppPages, Array.Empty<string>(), Save),
            new WorkflowActionInfo("navigate", "Go To Page", "Open another page of the app, e.g. tasks or tasks/{{Result.id}}", "fe-arrow-right", "Navigation",
                WorkflowRunsIn.AppPages, new[] { "route", "replace" }, Save),
            new WorkflowActionInfo("reloadRuntimeContext", "Sign In And Reload", "After OTP: sign in with the kept token and load the user's app", "fe-refresh-cw", "Session",
                WorkflowRunsIn.AppPages, Array.Empty<string>(), Save),
            new WorkflowActionInfo("onrender", "On Render", "Studio screens: fetch and draw a section's field metadata", "fe-layout", "Studio screens",
                WorkflowRunsIn.StudioScreens, new[] { "PageSectionId", "mode", "method", "url" }, Load),
            new WorkflowActionInfo("saveworkflowconfig", "Save Workflow Config", "Studio screens: save a workflow configuration to the server", "fe-code", "Studio screens",
                WorkflowRunsIn.StudioScreens, new[] { "mode", "method", "url" }, Save),
        };

        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["workflowjson"] = "saveworkflowconfig",
            ["goTo"] = "navigate",
            ["navigateTo"] = "navigate",
            ["message"] = "showMessage",
        };

        /// <summary>The action with this name (any case, or an older name), or null when nothing runs it.</summary>
        public static WorkflowActionInfo? Find(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var key = Aliases.TryGetValue(name.Trim(), out var alias) ? alias : name.Trim();
            return Actions.FirstOrDefault(a => a.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The standard spelling of an action name ("Save" → "save"); the name itself when unknown.</summary>
        public static string Canonical(string? name) => Find(name)?.Name ?? name?.Trim() ?? string.Empty;

        /// <summary>True when something carries the action out.</summary>
        public static bool IsSupported(string? name) => Find(name) != null;

        /// <summary>The actions Studio offers under an event (all of them when the event is unknown or empty).</summary>
        public static IEnumerable<WorkflowActionInfo> ForEvent(string? eventName)
            => string.IsNullOrWhiteSpace(eventName) || !Events.Any(e => e.Name.Equals(eventName, StringComparison.OrdinalIgnoreCase))
                ? Actions
                : Actions.Where(a => a.Events.Contains(eventName!, StringComparer.OrdinalIgnoreCase));
    }
}
