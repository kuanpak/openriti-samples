# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing agent in it (no startup hook, no profiler), so that any trace this app
# produces was added by the platform at deploy time.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY PlainEcho.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The Stack's contract: the app listens on 8080, which is this image's own
# default (ASPNETCORE_HTTP_PORTS=8080). No tracing variable is set here.
USER $APP_UID
ENTRYPOINT ["dotnet", "PlainEcho.dll"]
