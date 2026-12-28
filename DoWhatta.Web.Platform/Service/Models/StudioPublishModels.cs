using System;
using System.Collections.Generic;

namespace DoWhatta.Web.Platform.Service.Models
{
    /// <summary>One problem found by the publish checks. Path names the row, e.g. "feature:12".</summary>
    public class PublishIssueDto
    {
        public string Code { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>Result of the publish checks. Publish is refused while Errors is not empty.</summary>
    public class PublishCheckResultDto
    {
        public int ProductId { get; set; }
        public List<PublishIssueDto> Errors { get; set; } = new();
        public List<PublishIssueDto> Warnings { get; set; } = new();
        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>The version the API stored. Only the fields Studio shows are mapped.</summary>
    public class PublishedSnapshotDto
    {
        public int SnapshotId { get; set; }
        public int ProductId { get; set; }
        public int Version { get; set; }
        public DateTimeOffset PublishedAt { get; set; }
        public List<PublishIssueDto> Warnings { get; set; } = new();
    }

    /// <summary>Outcome of a publish request: the stored version, or the checks that blocked it, or a transport error.</summary>
    public class PublishOutcome
    {
        public PublishedSnapshotDto? Snapshot { get; set; }
        public PublishCheckResultDto? Blocked { get; set; }
        public string? Error { get; set; }
        public bool Succeeded => Snapshot != null;
    }
}
