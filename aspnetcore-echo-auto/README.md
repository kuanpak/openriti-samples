# An ASP.NET Core echo service, traced with no tracing code

The same echo service as [`aspnetcore-echo`](../aspnetcore-echo/), with one
difference that is the whole point: **this app contains no OpenTelemetry code
and no OpenTelemetry package.** It does not know it is traced. Every request
still becomes a trace on the project's **Traces** tab.

If you have an ASP.NET Core app and want its traces in the platform, this is
the folder to copy from. You need to change four lines in a Dockerfile and
nothing in your code.

## How it works

The .NET runtime loads a **startup hook** before it runs any of your code, if
the environment variable `DOTNET_STARTUP_HOOKS` names one. The OpenTelemetry
project publishes such a hook: it starts a span for every HTTP request the
app handles and exports it. So tracing becomes a property of the **image**,
not of the app.

```mermaid
flowchart LR
  A["request"] --> B["the runtime loads<br/>the startup hook"]
  B --> C["your app,<br/>unchanged"]
  B --> D["a span per request,<br/>made by the hook"]
  D --> E["the platform's<br/>collector"]
```

## What to copy

| File | What it does |
| --- | --- |
| `Dockerfile` | the three stages below: build, the hook, run. **The four `ENV` lines at the end are the whole setup.** |
| `Echo.csproj` | a plain `net11.0` web project. No OpenTelemetry package. |
| `Program.cs` | the echo endpoints. No tracing code. It only reads the trace id the hook made, to return it. |
| `workload.yaml` | the endpoint the platform routes to: one HTTP endpoint on port 8080, visible from outside |

The Dockerfile has three stages:

1. **`build`**: `dotnet publish` of your app, as any .NET image does.
2. **`otel`**: downloads the official automatic instrumentation from its
   GitHub release, checks the checksum the release publishes, and unpacks it.
   The version and the checksum are the two `ARG` lines at the top of the
   stage; change them together.
3. **run**: the `aspnet` image, your published app, and the unpacked hook.

The last stage sets these, and they are all a user needs to know:

```dockerfile
ENV DOTNET_STARTUP_HOOKS=/otel/net/OpenTelemetry.AutoInstrumentation.StartupHook.dll \
    OTEL_DOTNET_AUTO_HOME=/otel \
    OTEL_TRACES_EXPORTER=otlp \
    OTEL_EXPORTER_OTLP_ENDPOINT=http://opentelemetry-collector.openchoreo-observability-plane:4318 \
    OTEL_SERVICE_NAME=aspnetcore-echo-auto
```

| Variable | What it is for |
| --- | --- |
| `DOTNET_STARTUP_HOOKS`, `OTEL_DOTNET_AUTO_HOME` | load the hook. Keep them as they are. |
| `OTEL_TRACES_EXPORTER=otlp` | send traces over OpenTelemetry's protocol |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | **the collector's address.** This one is the platform's, the same on any OpenRiti install. Override it to send traces elsewhere. It is a base URL: the hook appends the path. |
| `OTEL_SERVICE_NAME` | **your app's name**, as the trace is listed under it. Change it. |

The hook does more than HTTP requests: it instruments database clients, HTTP
clients, messaging and more, by environment variable alone, with no code
changes. The list is in the project's
[README](https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation#instrumentations),
and its configuration is in [`config.md`](https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/blob/main/docs/config.md).

## Three things the Dockerfile had to work around

All three cost a build each, and all three are in the image, not in your app:

- **The SDK image has no `unzip`.** It is deliberately minimal: it has `curl`
  and `sha256sum`, and no `unzip`, `python` or `bsdtar`, and `tar` cannot read
  a zip. Installing `unzip` with `apt` works, but it makes the build depend on
  a Debian mirror being in sync: one was mid-sync during a build here, and
  `apt-get` returned 100. The image does have **Perl**, with the core module
  `IO::Uncompress::Unzip`, so the Dockerfile unpacks the release with that.
- **The release is pinned by checksum.** The download is checked against the
  SHA-256 that the release publishes in `checksums.txt`, so a changed archive
  fails the build instead of entering the image.
- **The hook's current release needs .NET 11.** v1.20.0 added
  `System.Diagnostics.DiagnosticSource` 11.0.0.0, and with the startup hook
  alone nothing loads that assembly beside a .NET 10 app, so the hook fails to
  initialise. It says so only in a log file inside the container
  (`/tmp/otel-dotnet-auto-*-StartupHook-*.log`, because the non-root user
  cannot create `/var/log/opentelemetry/dotnet`), and the app runs
  **untraced**, with no error anywhere else. That is why this sample targets
  `net11.0` and uses the `sdk:11.0` and `aspnet:11.0` images. For a .NET 10
  app, use the hook's previous release, or the CLR profiler path, which
  upstream's README documents.

## Create and deploy it, through the portal

1. **Push this folder to a Git repository** your platform can reach. A public
   one on GitHub is the simplest.
2. In the portal, **Create → Browse component templates → Webapp Traefik**.
3. **Component Metadata**: Project (yours), Namespace `default`, a Component
   Name (here `aspnetcore-echo-auto`), and a display name.
4. **Build & Deploy**: **Build from Source**, the workflow `dockerfile-builder`,
   then:

   | Field | Value here | Why |
   | --- | --- | --- |
   | Git Repository URL | the repository | |
   | Branch | `main` | |
   | Application Path | `/aspnetcore-echo-auto` | the folder, when the app is not the repository's root |
   | Context | `aspnetcore-echo-auto` | **relative to the repository's root**, not to the Application Path |
   | File Path | `aspnetcore-echo-auto/Dockerfile` | the same rule |

   If your app **is** the repository's root, the Application Path is `.` and
   both Docker paths keep their defaults (`.` and `./Dockerfile`).
5. **Webapp Traefik Details** is blank for Build from Source: the endpoint
   comes from `workload.yaml` in the folder, not from the form. Keep it there.
6. **Review**, then **Create**.

Then, on the component's page:

7. **Build Now**, on the Overview. The form's **Auto Deploy** is **No** for
   this source, so the first build starts by hand.
8. When the build is green, **Deploy → Create release → Continue → Create
   release**, then **Deploy** twice (the first press opens the overrides page).
9. The component's address is `https://<component>.<your-domain>`.

## Check it

```sh
curl -s "https://aspnetcore-echo-auto.<your-domain>/echo?message=hello" | jq
```

The answer carries a `traceId` that the app did not create: the hook did.
Within about half a minute the trace is on the project's **Traces** tab.

## When to use the other sample

`aspnetcore-echo` writes the same trace with the OpenTelemetry **SDK**. Use it
when you want a span of your own around a piece of work, an attribute on every
span that the runtime does not add, or control over sampling. Its README also
records what it took to make a trace appear in the platform, which this
sample benefits from.
