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
# The SDK image is deliberately minimal. It has curl and sha256sum, and it has
# no unzip, no python and no bsdtar; installing unzip with apt makes the build
# depend on a Debian mirror being in sync (one was not, once, and the build
# failed with apt's exit code 100). What the image does have is Perl, with
# IO::Uncompress::Unzip, so that is what unpacks the release. The loop below is
# the one the module's documentation gives for walking a zip file.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS otel
ARG OTEL_VERSION=v1.20.0
ARG OTEL_SHA256=95870d686a49da43bee01ec5981d5e608957b1a49bf479e40b257705fcbd301d
RUN set -eu; \
    curl -sSfL -o /tmp/otel.zip \
      "https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/releases/download/${OTEL_VERSION}/opentelemetry-dotnet-instrumentation-linux-glibc-x64.zip"; \
    echo "${OTEL_SHA256}  /tmp/otel.zip" | sha256sum -c -; \
    mkdir -p /otel; \
    perl -MIO::Uncompress::Unzip -MFile::Basename=dirname -MFile::Path=make_path -e ' \
      my $u = IO::Uncompress::Unzip->new("/tmp/otel.zip") \
          or die "Cannot open the zip: $IO::Uncompress::Unzip::UnzipError"; \
      my $status; \
      for ($status = 1; $status > 0; $status = $u->nextStream()) { \
        my $name = $u->getHeaderInfo()->{Name}; \
        next if $name =~ m{/$}; \
        die "bad member $name" if $name =~ m{(^|/)\.\.(/|$)}; \
        my $out = "/otel/$name"; \
        make_path(dirname($out)); \
        open(my $f, ">", $out) or die "$out: $!"; \
        binmode $f; \
        my $buff; \
        while (($status = $u->read($buff)) > 0) { print $f $buff } \
        close $f; \
      } \
      die "Error unpacking: $!" if $status < 0;'; \
    rm /tmp/otel.zip; \
    test -f /otel/net/OpenTelemetry.AutoInstrumentation.StartupHook.dll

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
