using sse_export_demo;
using System.Collections.Concurrent;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var jobs = new ConcurrentDictionary<string, ExportJob>();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/reports/export", (StartExportRequest request) =>
{
    var jobId = Guid.NewGuid().ToString("D");
    var job = new ExportJob
    {
        JobId = jobId,
        ReportType = string.IsNullOrWhiteSpace(request.ReportType)
            ? "monthly-sales"
            : request.ReportType,
        ShouldFail = request.Fail
    };

    jobs[jobId] = job;
    var eventsUrl = $"/api/reports/export/{jobId}/events";

    return Results.Accepted(eventsUrl, new
    {
        jobId,
        status = job.Status,
        eventsUrl
    });
});

app.MapGet("/api/reports/export/{jobId}/events", async (
    string jobId,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    if (!jobs.TryGetValue(jobId, out var job))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/event-stream";
    context.Response.Headers.CacheControl = "no-cache";
    job.Status = "running";

    try
    {
        await RunExportAsync(context, job, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        job.Status = "cancelled";
        job.CompletedAt = DateTimeOffset.UtcNow;
    }
});

app.Run();

static async Task RunExportAsync(
    HttpContext context,
    ExportJob job,
    CancellationToken cancellationToken)
{
    await WriteSseEventAsync(context, "connected", new
    {
        jobId = job.JobId,
        message = "Connected to export progress stream"
    }, cancellationToken);

    foreach (var step in ExportStep.All)
    {
        await Task.Delay(step.Delay, cancellationToken);

        if (job.ShouldFail && step.Percent == 60)
        {
            await FailExportAsync(context, job, cancellationToken);
            return;
        }

        job.Progress = step.Percent;
        job.Status = step.Percent == 100 ? "completed" : "running";

        if (step.Percent < 100)
        {
            await WriteSseEventAsync(context, "progress", new
            {
                jobId = job.JobId,
                percent = step.Percent,
                step = step.Name,
                message = step.Name
            }, cancellationToken);
        }
    }

    job.CompletedAt = DateTimeOffset.UtcNow;
    job.DownloadUrl = $"/downloads/report-{job.JobId}.csv";

    await WriteSseEventAsync(context, "done", new
    {
        jobId = job.JobId,
        percent = 100,
        message = "Report export completed",
        downloadUrl = job.DownloadUrl
    }, cancellationToken);
}

static async Task FailExportAsync(
    HttpContext context,
    ExportJob job,
    CancellationToken cancellationToken)
{
    job.Status = "failed";
    job.ErrorMessage = "Failed while generating report file";
    job.CompletedAt = DateTimeOffset.UtcNow;

    await WriteSseEventAsync(context, "failed", new
    {
        jobId = job.JobId,
        message = job.ErrorMessage
    }, cancellationToken);
}

static async Task WriteSseEventAsync(
    HttpContext context,
    string eventName,
    object data,
    CancellationToken cancellationToken)
{
    var json = JsonSerializer.Serialize(data);
    await context.Response.WriteAsync($"event: {eventName}\n", cancellationToken);
    await context.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
    await context.Response.Body.FlushAsync(cancellationToken);
}





