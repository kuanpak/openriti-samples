// An ASP.NET Core echo service for OpenRiti, with no tracing code at all.
//
// It echoes a request back as JSON. That is all it does. Every request still
// becomes a trace in the platform, because the image sets two environment
// variables (see the Dockerfile) that make the .NET runtime load the
// OpenTelemetry startup hook before the app starts. Nothing in this file knows
// about OpenTelemetry, spans, or the collector's address.
//
// The project next door, aspnetcore-echo, is the same service written with the
// OpenTelemetry SDK: use that one when you want a span of your own around a
// piece of work.

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Json(new
{
    service = "aspnetcore-echo-auto",
    message = "GET /echo?message=hello returns it back. POST /echo with any body returns the body back.",
}));

app.MapGet("/echo", async (HttpRequest req) =>
{
    var message = req.Query["message"].ToString();
    await Task.Delay(Random.Shared.Next(2, 25), req.HttpContext.RequestAborted); // a little work, so the request takes time
    return Results.Json(new
    {
        message,
        method = req.Method,
        path = req.Path.Value,
        receivedAtUtc = DateTimeOffset.UtcNow,
        // The id of the trace the runtime's hook started for this request. The
        // app reads it; it did not create it.
        traceId = System.Diagnostics.Activity.Current?.TraceId.ToString(),
    });
});

app.MapPost("/echo", async (HttpRequest req) =>
{
    using var reader = new StreamReader(req.Body);
    var body = await reader.ReadToEndAsync(req.HttpContext.RequestAborted);
    return Results.Text(body, req.ContentType ?? "text/plain");
});

app.MapGet("/healthz", () => Results.Ok("ok"));

app.Run();
