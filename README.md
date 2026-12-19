# openriti-samples

Sample content for the OpenRiti (OpenChoreo v1.3.5) build-from-source journey on the
k8s-playground cluster (milestone M18). Public, so the first build needs no git secret.

`webapp-react-nginx/` is `openchoreo/sample-workloads` @ `84fbb3d` (folder of the same name),
without its screenshot `output.png`: a React app served by nginx, with the platform's
`workload.yaml` (one HTTP endpoint on port 80, external) and a multi-stage `Dockerfile`.

`aspnetcore-echo/` is new (2026-12-16): an ASP.NET Core service that echoes a request and
exports OpenTelemetry spans to the platform's own collector, with a multi-stage `Dockerfile`.
The .NET OTLP exporter is given `/v1/traces` explicitly in `Program.cs`; see the folder's README.


`q42-stacks/` is new (2026-12-20): six more apps with no tracing code, one per Stack the platform
traces beside Python and .NET, each built and deployed by the platform and given its agent at deploy
time from one Component parameter. They share one rule: nothing in any of them mentions OpenTelemetry.

| folder | Stack | `tracing` on the Component |
| --- | --- | --- |
| `nodejs-express/` | Node.js 22, Express | `nodejs` |
| `java-spring/` | Java 21, Spring Boot 3.4 | `java` |
| `ruby-sinatra/` | Ruby 3.3, Sinatra 4 | `ruby` |
| `php-apache/` | PHP 8.4 with Apache | `php`, with `phpVersion: "8.4"` |
| `apache-httpd/` | Apache HTTPD 2.4 | `apache-httpd` |
| `nginx/` | Nginx 1.23.1 | `nginx` |

Two are narrower than they look. The Nginx image is 1.23.1 because the tracing agent supports only
1.22.0, 1.23.0 and 1.23.1 at this operator version; that image dates from 2022 and is not one to run
for real. PHP needs its version on the Component, because the agent is built per PHP release.
