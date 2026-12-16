# syntax=docker/dockerfile:1
# A multi-stage build: the SDK compiles and publishes, the runtime image only runs the result.
# OpenRiti's build workflow (dockerfile-builder) runs this with Podman 5.7 in its
# podman-runner image, which understands this file as written: nothing here is
# platform-specific.

# ---- 1. build and publish -------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, on its own: the layer is reused while only code changes.
COPY Echo.csproj ./
RUN dotnet restore Echo.csproj --nologo

COPY . ./
RUN dotnet publish Echo.csproj -c Release -o /app/out --nologo \
    /p:UseAppHost=false

# ---- 2. run ---------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# The image listens on 8080 by its own default (ASPNETCORE_HTTP_PORTS=8080), which
# is the port the component's endpoint names, so no port setting is needed here.
# Run as the image's built-in non-root user (APP_UID=1654).
WORKDIR /app
COPY --from=build /app/out ./

USER $APP_UID
ENTRYPOINT ["dotnet", "Echo.dll"]
