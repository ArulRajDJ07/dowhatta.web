using System.Collections.Generic;
using System.Text.Json;

namespace DoWhatta.Web.Platform.Service.DesignChat
{
    /// <summary>One chat turn. Role is "user" or "assistant". The client sends the whole history each time.</summary>
    public class DesignChatMessage
    {
        public string Role { get; set; } = "user";
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>One proposed change, in the shape of the Studio drafts API. Nothing is saved until the admin accepts.</summary>
    public class DesignChatItem
    {
        public int Sequence { get; set; }
        /// <summary>AddFeature, AddPage, AddSection, AddField, AddMenuItem, SetRoleAccess, AddEntityProperty, ...</summary>
        public string Kind { get; set; } = string.Empty;
        /// <summary>Id of this item inside the proposal, so other items can name it as their parent.</summary>
        public string Ref { get; set; } = string.Empty;
        /// <summary>The row this item sits under: a row the proposal adds (Ref) or one that exists (Id).</summary>
        public DesignChatParent? Parent { get; set; }
        /// <summary>Short name for the card on the canvas.</summary>
        public string DisplayName { get; set; } = string.Empty;
        public string? Rationale { get; set; }
        public JsonElement? Payload { get; set; }
    }

    /// <summary>Kind is "feature", "page", "section" or "menu". Ref names a proposal item, Id an existing row.</summary>
    public class DesignChatParent
    {
        public string Kind { get; set; } = string.Empty;
        public string? Ref { get; set; }
        public int? Id { get; set; }
    }

    public class DesignChatIssue
    {
        public string Code { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class DesignChatProposal
    {
        public string Summary { get; set; } = string.Empty;
        public List<DesignChatItem> Items { get; set; } = new();
        public DesignChatValidation Validation { get; set; } = new();
    }

    public class DesignChatValidation
    {
        public List<DesignChatIssue> Errors { get; set; } = new();
        public List<DesignChatIssue> Warnings { get; set; } = new();
    }

    public class DesignChatQuestion
    {
        public string Text { get; set; } = string.Empty;
        /// <summary>Shown as quick-reply chips.</summary>
        public List<string> Choices { get; set; } = new();
    }

    public class DesignChatRequest
    {
        public List<DesignChatMessage> Messages { get; set; } = new();
        /// <summary>The proposal now on the canvas, minus items the admin removed, so the AI revises it.</summary>
        public List<DesignChatItem>? PendingItems { get; set; }
    }

    /// <summary>Status is "ok", "unavailable" or "error".</summary>
    public class DesignChatReply
    {
        public string Status { get; set; } = "ok";
        public string Reply { get; set; } = string.Empty;
        public DesignChatQuestion? Question { get; set; }
        public DesignChatProposal? Proposal { get; set; }
        public string? Provider { get; set; }
        public bool IsOk => Status == "ok";
    }

    /// <summary>Provider is "claude" or "standin".</summary>
    public class DesignChatConfig
    {
        public bool Available { get; set; }
        public string Provider { get; set; } = "standin";
        public string? Model { get; set; }
    }

    public class DesignChatAcceptRequest
    {
        /// <summary>What the person asked for, kept with the draft as a record.</summary>
        public string Ask { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public List<DesignChatItem> Items { get; set; } = new();
    }

    public class DesignChatCreatedRow
    {
        public int Sequence { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string? Ref { get; set; }
        public int? RowId { get; set; }
    }

    /// <summary>What the API wrote. CreatedIds maps an item Ref to the id of the new row.</summary>
    public class DesignChatAccepted
    {
        public Dictionary<string, int> CreatedIds { get; set; } = new();
        public List<DesignChatCreatedRow> Created { get; set; } = new();
    }

    /// <summary>Accepted is set on success. Errors and Warnings come from a 400 (nothing was written). Error is any other failure.</summary>
    public class DesignChatAcceptOutcome
    {
        public DesignChatAccepted? Accepted { get; set; }
        public List<DesignChatIssue> Errors { get; set; } = new();
        public List<DesignChatIssue> Warnings { get; set; } = new();
        public string? Error { get; set; }
        public bool Succeeded => Accepted != null;
    }
}
