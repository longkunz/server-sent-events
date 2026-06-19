namespace sse_export_demo;

public sealed record ExportStep(int Percent, string Name, TimeSpan Delay)
{
    public static readonly ExportStep[] All =
    [
        new(5, "Received export request", TimeSpan.FromMilliseconds(500)),
        new(15, "Validating report parameters", TimeSpan.FromMilliseconds(800)),
        new(30, "Querying sales data", TimeSpan.FromMilliseconds(1200)),
        new(45, "Aggregating report data", TimeSpan.FromMilliseconds(1000)),
        new(60, "Generating CSV file", TimeSpan.FromMilliseconds(1200)),
        new(75, "Uploading generated file", TimeSpan.FromMilliseconds(1000)),
        new(90, "Finalizing export metadata", TimeSpan.FromMilliseconds(800)),
        new(100, "Export completed", TimeSpan.FromMilliseconds(500))
    ];
}
