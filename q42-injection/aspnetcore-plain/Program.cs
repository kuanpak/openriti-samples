// A plain ASP.NET Core app with no tracing code, for proving that the platform
// adds tracing. Nothing in this file mentions OpenTelemetry. That is the point:
// when the platform instruments this app, it does so from outside, and this
// file is unchanged.

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

static async Task<int> Count(int end)
{
    // A little asynchronous work, so the request has a measurable duration.
    var total = 0;
    for (var i = 0; i < end; i++)
    {
        await Task.Yield();
        total += i;
    }

    return total;
}

app.MapGet("/", async (HttpRequest request) => new
{
    path = request.Path.ToString(),
    message = "hello from ASP.NET Core",
    method = request.Method,
    calls = await Count(20000),
});

app.MapGet("/echo", async (string? message, HttpRequest request) => new
{
    path = request.Path.ToString(),
    message = message ?? "(none)",
    method = request.Method,
    calls = await Count(20000),
});

app.MapGet("/healthz", () => new
{
    status = "ok",
    runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
});

app.Run();
