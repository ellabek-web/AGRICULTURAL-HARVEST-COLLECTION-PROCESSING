# Agricultural Harvest Collection & Processing

The project contains:

- `backend/HarvestProcessing.Api`: ASP.NET Core API with EF Core and SQLite
- `backend/HarvestProcessing.Tests`: API integration tests
- `frontend`: Next.js application

## Requirements

- .NET SDK 10
- Node.js with npm

## First-time setup

Run from the project root in PowerShell:

```powershell
cd backend
dotnet tool restore
dotnet restore HarvestProcessing.slnx

cd ..\frontend
npm ci
```

## Run in development

Start the API in the first terminal:

```powershell
cd backend
dotnet run --project HarvestProcessing.Api
```

The API starts at `http://localhost:5299`. EF Core applies pending migrations
and seeds the development data automatically.

Start the frontend in a second terminal:

```powershell
cd frontend
npm run dev
```

Open `http://localhost:3000`.

Seeded usernames are `admin`, `harvester`, `processor`, `supervisor`, and
`manager`. The development password is `Harvest@2026`.

## Verification commands

Backend tests:

```powershell
cd backend
dotnet test HarvestProcessing.slnx
```

Frontend lint and production build:

```powershell
cd frontend
npm run lint
npm run build
```

## Run the production frontend locally

Build first, then start:

```powershell
cd frontend
npm run build
npm run start
```

The production frontend starts at `http://localhost:3000` and expects the API
at `http://localhost:5299`.

## Create a future database migration

After changing EF Core models:

```powershell
cd backend
dotnet tool restore
dotnet ef migrations add MigrationName `
  --project HarvestProcessing.Api `
  --startup-project HarvestProcessing.Api `
  --output-dir Data/Migrations
```

Review the generated migration and run the API. Startup applies pending
migrations automatically. To apply one manually instead:

```powershell
dotnet ef database update `
  --project HarvestProcessing.Api `
  --startup-project HarvestProcessing.Api
```
