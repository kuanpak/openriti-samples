// An ASP.NET Core echo service for OpenRiti.
//
// It does two things: echoes a request back as JSON, and exports a trace for
// every request to OpenRiti's OpenTelemetry collector. The platform attaches the
// component's identity to each span from the pod itself, so nothing here names
// a project, environment or component: the only platform fact this code knows
// is the collector's address, which arrives as OTEL_EXPORTER_OTLP_ENDPOINT.

using System.Diagnostics;
using System.Text.Json;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// The platform routes traffic to the port named on the component's endpoint
// (8080 in the component definition below). ASP.NET_CORE_URLS is set in the image.
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r
        // service.name is what the trace is listed under; it is the component's name.
        .AddService(builder.Configuration["SERVICE_NAME"] ?? "aspnetcore-echo",
                    serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString())
        .AddAttributes([new("service.namespace", builder.Environment.EnvironmentName)]))
    // The .NET SDK records which OpenTelemetry SDK made a trace, not which runtime.
    // Unlike the Java and Go SDKs it ships no runtime detector (checked in the
    // 1.22.0 assembly), so the runtime is added as the attributes those SDKs use.
    // The name is the one the semantic conventions give .NET ("dotnet"); the version
    // is read from FrameworkDescription, which is ".NET 10.0.16".
    .ConfigureResource(r => r.AddAttributes([
        new("process.runtime.name", "dotnet"),
        new("process.runtime.version", System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription.Split(' ')[1])]))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()   // one span per request
        .AddSource("Echo")                // the custom span below
        .AddOtlpExporter(o =>
        {
            // OTLP over HTTP posts each signal to its own path. The .NET exporter does
            // NOT append it: with HttpProtobuf the endpoint must be the full URL, or
            // spans go to the bare address and are silently dropped (the collector
            // answers 200 there and stores nothing).
            var baseUrl = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
                          ?? "http://opentelemetry-collector.openchoreo-observability-plane:4318";
            o.Endpoint = new Uri(baseUrl.TrimEnd('/') + "/v1/traces");
            o.Protocol = OtlpExportProtocol.HttpProtobuf;
        }));

var app = builder.Build();

app.MapGet("/", () => Results.Json(new
{
    service = "aspnetcore-echo",
    message = "GET /echo?message=hello returns it back. POST /echo with any body returns the body back.",
}));

app.MapGet("/echo", async (HttpRequest req) =>
{
    using var span = ActivitySourceProvider.Source.StartActivity("echo");
    var message = req.Query["message"].ToString();
    span?.SetTag("echo.message_length", message.Length);

    await Task.Delay(Random.Shared.Next(2, 25), req.HttpContext.RequestAborted); // a little work, so the span has a duration
    return Results.Json(new
    {
        message,
        method = req.Method,
        path = req.Path.Value,
        receivedAtUtc = DateTimeOffset.UtcNow,
        traceId = Activity.Current?.TraceId.ToString(),
        // the caller's address as this pod sees it: useful when checking what the router forwards
        remoteIpAddress = req.HttpContext.Connection.RemoteIpAddress?.ToString(),
    });
});

app.MapPost("/echo", async (HttpRequest req) =>
{
    using var span = ActivitySourceProvider.Source.StartActivity("echo.body");
    using var reader = new StreamReader(req.Body);
    var body = await reader.ReadToEndAsync(req.HttpContext.RequestAborted);
    span?.SetTag("echo.body_length", body.Length);
    return Results.Text(body, req.ContentType ?? "text/plain");
});

app.MapGet("/healthz", () => Results.Ok("ok"));

app.Run();

internal static class ActivitySourceProvider
{
    public const string Name = "Echo";
    public static readonly ActivitySource Source = new(Name);
}
