# syntax=docker/dockerfile:1
# Harvest Processing API — Docker image for Render (free plan).
#
# Build context is the backend/ folder (see render.yaml: dockerContext
# ./backend). That is why the paths below are relative to backend/, not
# the repo root — a repo-root context cannot find the .csproj here.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY HarvestProcessing.Api/HarvestProcessing.Api.csproj HarvestProcessing.Api/
RUN dotnet restore HarvestProcessing.Api/HarvestProcessing.Api.csproj

COPY HarvestProcessing.Api/ HarvestProcessing.Api/
RUN dotnet publish HarvestProcessing.Api/HarvestProcessing.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish ./

# Entrypoint: listens on $PORT when the host sets it (Render does) and
# starts the API. EF Core migrations + seeding run in-process at startup
# (Program.cs -> DbInitializer), so nothing else is needed here.
COPY entrypoint.sh ./
RUN chmod +x entrypoint.sh

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["./entrypoint.sh"]
