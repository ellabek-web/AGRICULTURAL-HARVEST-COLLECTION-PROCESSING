#!/bin/sh
# Harvest Processing API container entrypoint.
#
# - Render / any host that sets $PORT: listen on that port instead of
#   8080. (Render free web services set PORT and health-check that port.)
# - EF Core migrations + seeding run in-process at startup (Program.cs
#   calls DbInitializer.InitializeAsync), so this script does not run
#   migrations itself. Migrations are idempotent; on a database that is
#   already current the startup migrate is a fast no-op.
set -e

if [ -n "$PORT" ]; then
  export ASPNETCORE_URLS="http://+:$PORT"
fi

exec dotnet HarvestProcessing.Api.dll "$@"
