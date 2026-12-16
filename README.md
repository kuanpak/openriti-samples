# openriti-samples

Sample content for the OpenRiti (OpenChoreo v1.3.5) build-from-source journey on the
k8s-playground cluster (milestone M18). Public, so the first build needs no git secret.

`webapp-react-nginx/` is `openchoreo/sample-workloads` @ `84fbb3d` (folder of the same name),
without its screenshot `output.png`: a React app served by nginx, with the platform's
`workload.yaml` (one HTTP endpoint on port 80, external) and a multi-stage `Dockerfile`.

`aspnetcore-echo/` is new (2026-12-16): an ASP.NET Core service that echoes a request and
exports OpenTelemetry spans to the platform's own collector, with a multi-stage `Dockerfile`.
The .NET OTLP exporter is given `/v1/traces` explicitly in `Program.cs`; see the folder's README.

