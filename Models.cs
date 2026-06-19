namespace sse_export_demo;

public sealed class ExportJob
{
    public required string JobId { get; init; }
    public string ReportType { get; init; } = "monthly-sales";
    public bool ShouldFail { get; init; }
    public string Status { get; set; } = "pending";
    public int Progress { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
    public string? DownloadUrl { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed record StartExportRequest(string? ReportType, bool Fail);