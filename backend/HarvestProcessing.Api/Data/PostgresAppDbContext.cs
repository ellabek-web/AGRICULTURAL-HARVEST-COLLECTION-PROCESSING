using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// PostgreSQL flavour of <see cref="AppDbContext"/>.
///
/// Why a derived context instead of one context for both providers?
/// EF Core keeps one model snapshot per context type, and the snapshot is
/// provider-specific (SQLite uses <c>TEXT</c> columns and
/// <c>Sqlite:Autoincrement</c>, PostgreSQL uses <c>text</c> /
/// <c>timestamptz</c> / identity-by-default). A single context cannot carry
/// both snapshots, and a single migrations folder cannot hold both
/// providers' migrations.
///
/// So the providers split like this:
/// <list type="bullet">
/// <item><description><see cref="AppDbContext"/> itself is the SQLite
/// context — <c>Data/Migrations</c> holds the original 2 migrations and
/// snapshot, untouched, so a local SQLite database is never
/// re-migrated.</description></item>
/// <item><description><see cref="PostgresAppDbContext"/> — the PostgreSQL
/// context, with its own migrations folder
/// <c>Data/Migrations/Postgres</c> and its own snapshot.</description></item>
/// </list>
/// At runtime <c>Program.cs</c> registers the matching context and
/// exposes it as <see cref="AppDbContext"/> — every controller, service
/// and test keeps injecting <see cref="AppDbContext"/> and never sees the
/// difference. Tests keep using <see cref="AppDbContext"/> directly with
/// SQLite, also unchanged.
/// </summary>
public sealed class PostgresAppDbContext : AppDbContext
{
    public PostgresAppDbContext(DbContextOptions<PostgresAppDbContext> options)
        : base(options)
    {
    }
}
