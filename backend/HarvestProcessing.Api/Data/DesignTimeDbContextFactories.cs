using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// Design-time factory so <c>dotnet ef</c> can build the PostgreSQL
/// context without running the web host:
/// <code>
/// # PostgreSQL (Neon)
/// dotnet ef migrations add &lt;Name&gt; --context PostgresAppDbContext \
///   --project HarvestProcessing.Api --output-dir Data/Migrations/Postgres
///
/// # SQLite (local, default) — AppDbContext itself is the SQLite
/// # context, and its migrations live in Data/Migrations:
/// dotnet ef migrations add &lt;Name&gt; --context AppDbContext \
///   --project HarvestProcessing.Api --output-dir Data/Migrations
/// </code>
/// The provider is forced by the context type, not by configuration — so
/// generating Postgres migrations never depends on which connection string
/// happens to be in <c>appsettings.json</c>. A dummy local connection
/// string is used; no database connection is opened while scaffolding a
/// migration.
/// </summary>
public sealed class PostgresDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<PostgresAppDbContext>
{
    public PostgresAppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PostgresAppDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5432;Database=harvest_processing;Username=postgres;Password=<redacted>")
            .Options;
        return new PostgresAppDbContext(options);
    }
}
