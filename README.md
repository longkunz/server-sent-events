# SSE Export Report Progress Demo

A small ASP.NET Core demo showing how Server-Sent Events (SSE) can stream report-export progress from a server to a browser in real time.

The application creates an in-memory export job, starts processing when the browser opens an `EventSource` connection, and updates a progress bar until the job completes or fails.

## Features

- ASP.NET Core Minimal API on .NET 10
- Native browser `EventSource` API
- Named SSE events: `connected`, `progress`, `done`, and `failed`
- Live progress bar and event log
- Optional simulated failure flow
- In-memory jobs with no database, queue, or message broker
- Request cancellation when the browser disconnects
- Plain HTML, CSS, and JavaScript with no frontend build step

## Quick start

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A modern browser with `EventSource` support

### Run locally

```powershell
dotnet run
```

Open the HTTP URL printed by ASP.NET Core, normally:

```text
http://localhost:5144
```

Click **Start Export** to run the successful flow. Enable **Simulate failure** before starting to see the `failed` event flow.

## How it works

1. The browser sends `POST /api/reports/export` to create an in-memory job.
2. The API returns a `jobId` and an SSE endpoint in `eventsUrl`.
3. The browser opens the endpoint with `EventSource`.
4. The server simulates export steps and flushes an event after each step.
5. The UI updates its progress bar and log from each event.
6. The stream closes after a terminal `done` or `failed` event.

This architecture is intentionally optimized for demonstrating SSE. The export work runs inside the SSE request rather than in a background worker.

## API

### Create an export job

```http
POST /api/reports/export
Content-Type: application/json
```

```json
{
  "reportType": "monthly-sales",
  "fail": false
}
```

Successful response: `202 Accepted`

```json
{
  "jobId": "7f6c6e0e-67b4-4f4c-996e-5aa9f7d1d43b",
  "status": "pending",
  "eventsUrl": "/api/reports/export/7f6c6e0e-67b4-4f4c-996e-5aa9f7d1d43b/events"
}
```

### Stream export progress

```http
GET /api/reports/export/{jobId}/events
Accept: text/event-stream
```

Unknown job IDs return `404 Not Found`.

## SSE events

| Event | Purpose | Key fields |
| --- | --- | --- |
| `connected` | Confirms that the stream is open | `jobId`, `message` |
| `progress` | Reports a completed export step | `jobId`, `percent`, `step`, `message` |
| `done` | Completes a successful export | `jobId`, `percent`, `message`, `downloadUrl` |
| `failed` | Completes a simulated failure | `jobId`, `message` |

Each event follows the standard SSE wire format:

```text
event: progress
data: {"jobId":"...","percent":45,"message":"Aggregating report data"}

```

## Project structure

```text
sse-export-demo/
├── Program.cs                 # Minimal API and SSE streaming logic
├── Models.cs                  # Request and in-memory job models
├── ExportStep.cs              # Simulated export steps
├── sse-export-demo.csproj
└── wwwroot/
    ├── index.html             # Demo UI
    ├── app.js                 # EventSource and UI behavior
    └── styles.css             # Demo styling
```

## Validation

```powershell
dotnet build
```

The implementation has been smoke-tested for:

- Static page response
- Successful stream ending in `done`
- Simulated stream ending in `failed`
- Unknown job returning `404`

## Known limitations

- Jobs only run while an SSE client is connected.
- Jobs and progress are not persisted across application restarts.
- Reconnection with `Last-Event-ID` is not implemented.
- Multiple subscribers for one job are not supported.
- Authentication and authorization are intentionally omitted.
- The download URL is a UI placeholder and does not serve a generated file.

For a production system, move export processing to a background worker and add durable job storage, authorization, cleanup, and resumable event delivery.