# Deployment — Agricultural Harvest Collection & Processing

Free deployment with no credit card, the same stack as PestiTrack:

| Piece    | Host    | Plan       | What it runs                          |
|----------|---------|------------|---------------------------------------|
| Database | Neon    | Free       | PostgreSQL 18, Frankfurt, 512 MB      |
| Backend  | Render  | Free       | .NET 10 API in Docker, Frankfurt      |
| Frontend | Vercel  | Free Hobby | Next.js 16.5 app                      |

Local development is unchanged: the API still uses its SQLite file
(`harvest_processing.db`) and the frontend still runs on
`http://localhost:3000` against `http://localhost:5299`.

## How the code decides which database to use

`backend/HarvestProcessing.Api/Data/DatabaseProvider.cs`
(`DatabaseOptions.Resolve`) picks the provider at startup:

1. `DATABASE_URL` env var — if it starts with `postgres://`, the provider
   is PostgreSQL. This is what Render + Neon use, so a Render service
   wired to Neon needs no other database setting.
2. `Database:Provider` / `DATABASE_PROVIDER` — `PostgreSql` or `Sqlite`
   (or `Auto`, the default).
3. Otherwise the connection string is auto-detected: a `postgres://` URL
   or a `Host=` string is PostgreSQL, anything else is SQLite.

The Neon URL is converted to an Npgsql connection string inside
`DatabaseOptions.ConvertDatabaseUrlToNpgsqlConnectionString`, which:

- drops Neon's `?options=endpoint%3D...` query parameter (Npgsql does
  not understand it),
- rewrites a pooled host (`...-pooler....`) to the direct endpoint,
  because Npgsql cannot reliably negotiate SSL through Neon's PgBouncer
  pooler,
- forces SSL, and caps the connection pool at 10 (Render free + Neon
  free both cap concurrent connections).

### Files added / changed for deployment

| File | What it does |
|------|--------------|
| `backend/HarvestProcessing.Api/HarvestProcessing.Api.csproj` | Adds `Npgsql.EntityFrameworkCore.PostgreSQL` (the Postgres EF Core provider). SQLite stays for local dev. |
| `backend/HarvestProcessing.Api/Data/DatabaseProvider.cs` | **New.** Provider resolution + Neon URL conversion (above). |
| `backend/HarvestProcessing.Api/Data/AppDbContext.cs` | **Changed.** Constructor now takes non-generic `DbContextOptions` (so the Postgres context can pass its own typed options through), and the group-leader unique-index filter is provider-aware: `"IsGroupLeader" = 1` on SQLite, `"IsGroupLeader"` on PostgreSQL (SQLite stores booleans as 0/1; Postgres has a real boolean). The SQLite migrations are untouched. |
| `backend/HarvestProcessing.Api/Data/PostgresAppDbContext.cs` | **New.** PostgreSQL flavour of `AppDbContext`, with its own migrations in `Data/Migrations/Postgres` and its own snapshot (EF Core keeps one provider-specific snapshot per context type). |
| `backend/HarvestProcessing.Api/Data/DesignTimeDbContextFactories.cs` | **New.** Design-time factory so `dotnet ef` can build the Postgres context without running the web host. |
| `backend/HarvestProcessing.Api/Data/Migrations/Postgres/` | **New, generated.** The first Postgres migration (`InitialPostgres`) — the full current schema, created with `dotnet ef migrations add`, not hand-written. |
| `backend/HarvestProcessing.Api/Program.cs` | **Changed.** Registers the Postgres context (exposed as `AppDbContext`, so controllers/services/tests are unchanged) when the provider is PostgreSQL, SQLite otherwise. CORS origins now come from `Cors:AllowedOrigins` / `Cors__AllowedOrigins` (comma-separated) plus the localhost defaults. `Jwt:Key` is already read from configuration, so `Jwt__Key` on Render overrides the dev secret. |
| `backend/Dockerfile` | **New.** .NET 10 SDK build stage + ASP.NET runtime stage. Build context is `backend/` (see `render.yaml`). |
| `backend/entrypoint.sh` | **New.** Listens on `$PORT` when the host sets it (Render does). Migrations + seeding run in-process at startup (`Program.cs` → `DbInitializer`), so the script just starts the API. |
| `backend/.dockerignore` | **New.** Keeps `bin/`, `obj/` and the local `.db` files out of the Docker build context. |
| `render.yaml` | **New.** Render free Docker web service, Frankfurt, health check `/api/health`, Docker build context `./backend`. |
| `.gitignore` | **New.** Excludes `bin/`, `obj/`, `*.db`, `node_modules/`, `.next/`. (The old `bin/`/`.db` files already tracked in git stay on GitHub until they are removed with a normal `git rm` push — the snapshot push used for this change cannot delete files.) |
| `DEPLOYMENT.md` | This file. |

### What did NOT change

- No controller, model, DTO, or business logic changed (except the
  Postgres filter plumbing above).
- No frontend code changed: `frontend/lib/api.ts` already reads the API
  address from `NEXT_PUBLIC_API_URL`.
- The seeded users/password are unchanged (`admin`, `harvester`,
  `processor`, `supervisor`, `manager` / `Harvest@2026`). Change the
  admin password after the first live sign-in.
- Login is stateless JWT, so unlike cookie-based apps a redeploy does
  not log anyone out — no data-protection key storage is needed.

### Dates and PostgreSQL

All timestamps are `DateTime.UtcNow` (Kind = Utc) and all calendar dates
are `DateOnly`, which Npgsql maps to Postgres `date`. There is no
`DateTime`-from-`DateOnly` conversion anywhere in the codebase, so the
`timestamptz` failure that bit PestiTrack (Unspecified kind rejected by
Postgres) cannot happen here.

## Step 1 — Neon (database)

1. Go to [neon.tech](https://neon.tech) and sign in (free account, no
   credit card).
2. **Create project**: name it `harvest-processing`, region
   **AWS Europe Central 1 (Frankfurt)** to sit next to Render, Postgres
   18, default branch `production`.
3. On the project dashboard, copy the connection string. It looks like:
   `postgres://<user>:<password>@<host>/<database>?sslmode=require`
4. Keep it somewhere safe — it goes into Render in Step 2, and it is a
   secret: never commit it to git.

## Step 2 — Render (backend API)

Option A — Blueprint (recommended, uses `render.yaml` in this repo):

1. In Render: **New → Blueprint**, point it at
   `ellabek-web/AGRICULTURAL-HARVEST-COLLECTION-PROCESSING`.
2. Render creates the `harvest-processing-api` service from `render.yaml`.

Option B — manual service (same settings):

1. In Render: **New → Web Service**, point it at the same repo.
2. **Runtime: Docker**, **Plan: Free**, **Region: Frankfurt**.
3. **Docker Build Context Directory: `./backend`** and
   **Dockerfile Path: `./backend/Dockerfile`** — this is the step that
   breaks the first deploy if it is left at the repo root.
4. **Health Check Path: `/api/health`**.

Then, in the service **Environment** tab, set these (paste values, do
not commit them):

| Variable | Value |
|----------|-------|
| `DATABASE_URL` | The Neon connection string from Step 1 (mark as secret) |
| `DATABASE_PROVIDER` | `PostgreSql` |
| `Jwt__Key` | A real secret, **at least 32 characters**, random (mark as secret). Generate one, e.g. `openssl rand -base64 48`. Without this, tokens would be signed with the dev secret in `appsettings.json`. |
| `Cors__AllowedOrigins` | Leave as the placeholder for now; set it to your Vercel URL in Step 3 |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

5. **Manual Deploy → Deploy latest commit** (or wait for auto-deploy).
6. Watch the deploy logs: the first start applies the Postgres
   migration and seeds the 5 roles, 5 users, 6 groups and sample
   harvests. Then check:
   `https://harvest-processing-api.onrender.com/api/health` → 
   `{"status":"healthy", ...}`.
   Render free sleeps after 15 minutes idle, so the first request after
   a pause takes ~30–60 seconds while it wakes. That is normal — retry
   once before diagnosing an error.

## Step 3 — Vercel (frontend)

1. In Vercel: **Add New → Project**, import
   `ellabek-web/AGRICULTURAL-HARVEST-COLLECTION-PROCESSING`.
2. **Root Directory: `frontend`** (the Next.js app lives there, not at
   the repo root).
3. Framework preset: Next.js. Build command `npm run build` is the
   default; leave it.
4. Environment variable (Production):
   `NEXT_PUBLIC_API_URL` = `https://harvest-processing-api.onrender.com/api`
   (your Render URL from Step 2, with `/api` on the end — the frontend
   appends paths like `/auth/login` to this value).
5. Deploy. You get a URL like `https://<your-project>.vercel.app`.
6. **Back in Render**, set `Cors__AllowedOrigins` to exactly that Vercel
   URL (no trailing slash) and redeploy/restart the API. Without this,
   the browser blocks every API call from the frontend (CORS error).
   If you add a custom domain later, add it to the same comma-separated
   list.

## Step 4 — Verify live

1. Open the Vercel URL. Sign in as `admin` / `Harvest@2026`.
2. Check the dashboard lists the 6 seeded groups and the sample
   harvest/processing records.
3. Create one test harvest record, confirm it appears, then delete or
   leave it — it is sample data, not production data.
4. **Change the admin password** (and the other seeded passwords) — the
   seeded password is public in this repo's README.
5. Direct API checks (replace the host with your Render URL):
   - `GET /api/health` → 200 `{"status":"healthy"}`
   - `POST /api/auth/login` with `{"username":"admin","password":"Harvest@2026"}`
     → 200 with a token
   - `GET /api/groups` with `Authorization: Bearer <token>` → 200, 6 groups

## Creating a future database migration

After changing EF Core models, generate **both** migrations:

```powershell
cd backend
dotnet tool restore

# SQLite (local)
dotnet ef migrations add <Name> --context AppDbContext `
  --project HarvestProcessing.Api --output-dir Data/Migrations

# PostgreSQL (Neon)
dotnet ef migrations add <Name> --context PostgresAppDbContext `
  --project HarvestProcessing.Api --output-dir Data/Migrations/Postgres
```

Review both generated migrations. Startup applies pending migrations
automatically on either provider, so a normal push + Render redeploy
applies the Postgres one in the cloud.

## Troubleshooting

- **Login fails on Vercel but works locally** — check `Jwt__Key` is set
  in Render (a token signed with one key cannot be validated with
  another), and that `NEXT_PUBLIC_API_URL` points at the Render URL
  with `/api`.
- **CORS error in the browser console** — `Cors__AllowedOrigins` in
  Render does not exactly match the Vercel URL (including `https://`,
  no trailing slash). Save it and restart the service.
- **First request hangs / 502** — Render free instance is waking from
  sleep. Wait ~60 seconds and retry.
- **Migration error on first start** — read the Render deploy logs.
  The startup migration is idempotent; a failure usually means
  `DATABASE_URL` is wrong or the Neon project is paused.
- **500 saving a record** — read the exact error in the Render logs
  before changing code; a 500 right after a restart or wake is often
  transient — recheck it first.
