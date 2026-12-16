# syntax=docker/dockerfile:1
# A multi-stage build: the SDK compiles and publishes, the runtime image runs the
# result with the OpenTelemetry startup hook beside it.
# OpenRiti's build workflow (dockerfile-builder) runs this with Podman 5.7 in its
# podman-runner image.

# ---- 1. build and publish -------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, on its own: the layer is reused while only code changes.
COPY Echo.csproj ./
RUN dotnet restore Echo.csproj --nologo

COPY . ./
RUN dotnet publish Echo.csproj -c Release -o /app/out --nologo \
    /p:UseAppHost=false

# ---- 2. the OpenTelemetry startup hook ------------------------------------
# One download for the whole image: the official automatic instrumentation for
# .NET, from its GitHub release, with the checksum that release publishes. The
# zip holds a StartupHook.dll the runtime loads before any app code, and the
# libraries it needs. Nothing is installed into the app itself.
# This stage is the SDK image, which is deliberately minimal: it has curl and
# sha256sum, and unzip is added here. The stage is build-time only, so the app's
# image does not grow by it.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS otel
ARG OTEL_VERSION=v1.20.0
ARG OTEL_SHA256=95870d686a49da43bee01ec5981d5e608957b1a49bf479e40b257705fcbd301d
RUN set -eu; \
    apt-get update -qq; \
    apt-get install -y -qq --no-install-recommends unzip; \
    rm -rf /var/lib/apt/lists/*; \
    curl -sSfL -o /tmp/otel.zip \
      "https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/releases/download/${OTEL_VERSION}/opentelemetry-dotnet-instrumentation-linux-glibc-x64.zip"; \
    echo "${OTEL_SHA256}  /tmp/otel.zip" | sha256sum -c -; \
    mkdir -p /otel; \
    unzip -q /tmp/otel.zip -d /otel; \
    rm /tmp/otel.zip

# ---- 3. run ---------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# The image listens on 8080 by its own default (ASPNETCORE_HTTP_PORTS=8080), which
# is the port the component's endpoint names, so no port setting is needed here.
WORKDIR /app
COPY --from=build /app/out ./
COPY --from=otel /otel /otel

# The two settings that turn tracing on, and the two that say where the traces go.
# With these, the runtime loads the hook, the hook starts a span for every HTTP
# request the app handles, and exports it over OTLP/HTTP. The collector's address
# is the platform's, from the observability plane's chart; override it with
# OTEL_EXPORTER_OTLP_ENDPOINT to send traces somewhere else.
#
# OTEL_EXPORTER_OTLP_ENDPOINT is a base URL: the hook appends /v1/traces itself.
ENV DOTNET_STARTUP_HOOKS=/otel/net/OpenTelemetry.AutoInstrumentation.StartupHook.dll \
    OTEL_DOTNET_AUTO_HOME=/otel \
    OTEL_TRACES_EXPORTER=otlp \
    OTEL_EXPORTER_OTLP_ENDPOINT=http://opentelemetry-collector.openchoreo-observability-plane:4318 \
    OTEL_SERVICE_NAME=aspnetcore-echo-auto

# Run as the image's built-in non-root user (APP_UID=1654).
USER $APP_UID
ENTRYPOINT ["dotnet", "Echo.dll"]
