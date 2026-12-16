# An ASP.NET Core echo service on OpenRiti, with traces

An ASP.NET Core app that echoes requests, and a trace for each one on the
project's **Traces** tab. There are two ways to get there, and they are two
folders in this repository:

| Folder | What you write | For whom |
| --- | --- | --- |
| [`aspnetcore-echo-auto`](../aspnetcore-echo-auto/) | **nothing about tracing.** No OpenTelemetry package, no tracing code | anyone with an ASP.NET Core app who wants traces in the platform |
| `aspnetcore-echo` (this folder) | the OpenTelemetry SDK in `Program.cs` | when you want a span of your own around a piece of work, or an attribute the runtime does not add |

Start with `aspnetcore-echo-auto`. The runtime's startup hook writes the
request span for you, from four environment variables in the Dockerfile. Come
back to this folder when you need more than a span per request.

This README describes the SDK version, and what it took to make the trace
appear in the platform.
```mermaid
sequenceDiagram
    participant B as Browser or curl
    participant R as Router (Traefik)
    participant A as aspnetcore-echo pod
    participant C as OpenTelemetry collector
    participant S as OpenSearch

    B->>R: GET https://aspnetcore-echo.<your-domain>/echo?message=hi
    R->>A: HTTPRoute, port 8080
    A-->>B: { "message": "hi", "traceId": "…" }
    A-)C: OTLP/HTTP, the request's span
    C->>C: attach the pod's openchoreo.dev/* labels, tail-sampling
    C->>S: store in otel-traces-yyyy-MM-dd
    Note over S: the project's Traces tab reads this index
```

## What is in the app

| File | What it does |
| --- | --- |
| `Echo.csproj` | `net10.0`, the OpenTelemetry packages (`Extensions.Hosting` 1.22.0, `Instrumentation.AspNetCore` 1.21.0, `Exporter.OpenTelemetryProtocol` 1.22.0) |
| `Program.cs` | `GET /echo?message=…` and `POST /echo` return what they were given; `AddAspNetCoreInstrumentation()` starts a span per request; the exporter sends it over OTLP/HTTP |
| `Dockerfile` | multi-stage, `sdk:10.0` then `aspnet:10.0`, non-root, listens on 8080 |
| `component.yaml` | the Component as OpenRiti stores it, for creating it with `kubectl apply` |

The trace needs nothing platform-specific in the code. The platform identifies
the pod that sent a span by its address and copies the pod's labels onto the
span, so the trace is filed under the component without the app naming a
project, environment or component.

## Create and deploy it, through the portal

1. **Push this folder to a Git repository.** A public one on GitHub is the
   simplest; for a private one, create a Secret with the Git credentials first
   and name it in the form's **Git Secret** field.
2. In the portal, **Create → Browse component templates → Webapp Traefik**.
3. Fill the four steps:

| Step | Field | Value |
| --- | --- | --- |
| 1. Component Metadata | Namespace | `default` |
| | Project | `demo` |
| | Component Name | `aspnetcore-echo` |
| | Display Name | `ASP.NET Core Echo` |
| 2. Build & Deploy | Deployment Source | **Build from Source** |
| | Build Workflow | `dockerfile-builder (cluster)`, the only one listed |
| | Git Repository URL | `https://github.com/<you>/openriti-samples` |
| | Branch | `main` |
| | Application Path | `/aspnetcore-echo`, the folder this README is in |
| | Docker Context | `aspnetcore-echo` |
| | Docker File Path | `aspnetcore-echo/Dockerfile` |
| | Git Secret | leave empty for a public repository |
| 3. Webapp Traefik Details | nothing to fill | the endpoint comes from `workload.yaml` (below) |
| 4. Review | | **Create** |

**The Docker path and the context are relative to the repository's root, not
to the Application Path.** The build stops in `build-image` with `Dockerfile
not found at: './Dockerfile'` if they are left at the defaults in a repository
with more than one folder. That is what the first build of this sample did.
For a repository whose root is the application, `.` and `./Dockerfile` are right.

**Step 3 is blank for Build from Source.** Its help says why: endpoints,
environment variables and file mounts come from a `workload.yaml` in the
application path, or from the Deploy page after the first build. This folder
has one: an HTTP endpoint on 8080, marked `external`, which is what gives the
component its address. Without the file the build generates a default workload
with no external endpoint, and the app deploys but is reachable only inside the
cluster.

The form makes the Component. **To start the first build, use Build Now**: the
form's defaults for this source are Auto Deploy **No** and CI Platform `none`,
so nothing starts on its own. Open the component and press **Build Now**; the
run's steps are `checkout-source`, `build-image`, `publish-image` and
`generate-workload-cr`, each with its log. The build creates the Workload that
deploys the image.

**Auto Build is a webhook from GitHub, not a poll.** Every automatic build on
this cluster arrived as a `GitHub-Hookshot` call to `/api/v1alpha1/autobuild`.
It fires for a repository that has the webhook registered on it; for any other
repository, or a branch push the hook does not cover, use Build Now.

When the build succeeds, **Deploy** shows Development with the image, and the
address is

```
https://aspnetcore-echo.<your-domain>
```

A second click, **Promote**, is needed before anything reaches Production.

## Or create it from Git

The portal is the easier path and the one to prefer. If you want the objects in
Git, the same three steps are done by hand, in this order:

1. **Component**: `kubectl apply -f component.yaml`. On its own this does
   nothing further: the controller logs `Workload for component not found,
   waiting for workload to be created` until step 3.
2. **Build**: in the portal, the component's **Build Now** (or `POST
   /api/v1alpha1/autobuild`). It publishes
   `<registry>/<namespace>-<project>-<name>:v1-<commit>` to the local registry
   and writes a ComponentRelease.
3. **Workload**: points at that image and names the endpoint. The platform's
   own working one is shaped like this:

```yaml
apiVersion: openchoreo.dev/v1alpha1
kind: Workload
metadata:
  name: aspnetcore-echo
  namespace: default
spec:
  owner:
    componentName: aspnetcore-echo
    projectName: demo
  container:
    image: <registry>/<namespace>-<project>-<name>:v1-<commit>
    # Optional. An environment variable is set here, not on the Component.
    # env:
    #   - key: OTEL_EXPORTER_OTLP_ENDPOINT
    #     value: http://opentelemetry-collector.openchoreo-observability-plane:4318
  endpoints:
    webapp-endpoint:
      port: 8080            # the port the image listens on
      type: HTTP
      visibility: [external]   # what makes the public address
```

`container.image` must be an image that already exists: the Workload comes
**after** the build. An empty image is refused with `422`, which is the
platform's most common first-build error.

## Check it

```sh
curl -s "https://aspnetcore-echo.<your-domain>/echo?message=hello" | jq
```

The answer carries a `traceId`. In the portal, open the **demo** project and its
**Traces** tab: the trace is listed after about fifteen seconds, under
`service.name = aspnetcore-echo`.

The component's **Logs** tab shows the request lines that ASP.NET Core writes.

## Three things to know about traces on this platform

- **A trace appears twice at first.** The collector stores a span as it
  arrives, then again with the pod's labels about fifteen seconds later, after
  its sampling wait. Only the second copy is filed under the component.
- **Sampling is 10 spans per second, for the whole cluster.** That is the
  collector's default (`tail_sampling`, `rate_limiting`). A load test will lose
  most of its traces until the operator raises it.
- **The collector has no authentication.** Any pod that can reach the Service
  can send spans to it.

## To change where traces go

The app reads `OTEL_EXPORTER_OTLP_ENDPOINT` and falls back to the collector's
in-cluster address, `http://opentelemetry-collector.openchoreo-observability-plane:4318`.
To send traces somewhere else as well, for example to the cluster's own
monitoring (Grafana's Tempo, through Alloy at `http://alloy.monitoring:4318`),
add a second `AddOtlpExporter` in `Program.cs`.

The cluster's OpenTelemetry Operator has a .NET auto-instrumentation rule, but
it is not applied to components on this build: no trait adds it. The
instrumentation in this app is why its traces exist.

## What was verified, and what was not

Run on 2026-12-16, against this cluster:

| Part | How | Result |
| --- | --- | --- |
| The app compiles and runs | `dotnet build` and `dotnet publish` on a PC | 0 warnings, 0 errors |
| Its trace reaches OpenRiti's store | ran the published app, one request to `/echo`, read OpenSearch | 2 spans stored for the request's `traceId`: `GET /echo` and `echo` |
| The image builds with the platform's builder | `ghcr.io/openchoreo/podman-runner:v1.2`, the workflow's own image, on the cluster | exit 0 in 100 s, 235 MB |
| The image runs | started it from the builder, one request | `Now listening on: http://[::]:8080`, then the echo answer |
| The public address and the portal's Create | run on 2026-12-16, through the form and **Build Now** | four steps in 2 min 32 s; the address is `https://<component>.<your-domain>`, made by the endpoint in `workload.yaml`; the request's trace was on the project's **Traces** tab |

One fault was found and fixed on the way, and it is the reason `Program.cs`
appends `/v1/traces` itself: with `HttpProtobuf`, the .NET exporter sends to
the endpoint exactly as given, and the collector answers `200` to a bare
address while storing nothing. Traces vanish without an error.
