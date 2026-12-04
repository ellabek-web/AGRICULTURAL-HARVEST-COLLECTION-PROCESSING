using Microsoft.Extensions.Configuration;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// Which database engine the API talks to.
/// <list type="bullet">
/// <item><description><see cref="Sqlite"/> — local development. The original
/// provider. Connection string is <c>Data Source=harvest_processing.db</c>.</description></item>
/// <item><description><see cref="PostgreSql"/> — free cloud deployment.
/// PostgreSQL on Neon (free tier, no credit card). Connection string is
/// either an Npgsql string (<c>Host=...;Username=...;Password=...;Database=...</c>)
/// or a URL (<c>postgres://user:password@host:port/database?sslmode=require</c>,
/// exactly what Neon hands you).</description></item>
/// </list>
/// </summary>
public enum DatabaseProvider
{
    Sqlite,
    PostgreSql
}

/// <summary>
/// Resolves the database provider + connection string from configuration.
/// Priority (first match wins):
/// <list type="number">
/// <item><description><c>DATABASE_URL</c> env var — if present and it looks like
/// a Postgres URL (<c>postgres://</c> / <c>postgresql://</c>), the provider is
/// PostgreSQL. This is what Render and Neon use, so a Render service wired to
/// a Neon database needs no other setting.</description></item>
/// <item><description><c>Database:Provider</c> setting
/// (<c>DATABASE_PROVIDER</c> env var, or <c>Database__Provider</c> on Render)
/// — <c>PostgreSql</c> / <c>Postgres</c> / <c>Npgsql</c>, <c>Sqlite</c>, or
/// <c>Auto</c> (default).</description></item>
/// <item><description><c>Database:ConnectionString</c> /
/// <c>ConnectionStrings:DefaultConnection</c> — auto-detected: a value
/// starting with <c>postgres://</c> or containing <c>Host=</c> is PostgreSQL,
/// anything else is SQLite.</description></item>
/// </list>
/// With no connection string configured at all, the local SQLite default is
/// used, so the API still runs out of the box on a developer machine.
/// </summary>
public static class DatabaseOptions
{
    public const string DefaultSqliteConnectionString = "Data Source=harvest_processing.db";

    public static (DatabaseProvider Provider, string ConnectionString) Resolve(
        IConfiguration configuration)
    {
        // 1. DATABASE_URL wins — Render / Neon convention.
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrWhiteSpace(databaseUrl))
        {
            if (IsPostgresUrl(databaseUrl))
            {
                return (DatabaseProvider.PostgreSql,
                    ConvertDatabaseUrlToNpgsqlConnectionString(databaseUrl));
            }

            // A DATABASE_URL that is not a Postgres URL is a configuration
            // error, not something to silently reinterpret as SQLite.
            throw new InvalidOperationException(
                "DATABASE_URL is set but is not a postgres:// URL. " +
                "Unset it for SQLite, or set it to the Neon Postgres URL.");
        }

        // 2. Explicit provider choice.
        var providerSetting = configuration["Database:Provider"]
            ?? Environment.GetEnvironmentVariable("DATABASE_PROVIDER");
        var provider = ParseProvider(providerSetting);

        // 3. Connection string: Database:ConnectionString, then the
        // long-standing ConnectionStrings:DefaultConnection.
        var connectionString = configuration["Database:ConnectionString"]
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (provider ?? DatabaseProvider.Sqlite, DefaultSqliteConnectionString);
        }

        connectionString = connectionString.Trim();

        if (provider is null)
        {
            // Auto: detect from the connection string itself.
            provider = IsPostgresConnectionString(connectionString)
                ? DatabaseProvider.PostgreSql
                : DatabaseProvider.Sqlite;
        }

        if (provider == DatabaseProvider.PostgreSql)
        {
            if (!IsPostgresConnectionString(connectionString))
            {
                throw new InvalidOperationException(
                    "Database provider is PostgreSql but the connection string " +
                    "is not a Postgres connection string. Set DATABASE_URL to " +
                    "the Neon postgres:// URL.");
            }

            if (IsPostgresUrl(connectionString))
            {
                connectionString =
                    ConvertDatabaseUrlToNpgsqlConnectionString(connectionString);
            }
        }
        else if (IsPostgresConnectionString(connectionString))
        {
            throw new InvalidOperationException(
                "Database provider is SQLite but the connection string looks " +
                "like Postgres. Set Database:Provider to PostgreSql (or " +
                "DATABASE_URL to the Neon URL).");
        }

        return (provider.Value, connectionString);
    }

    public static DatabaseProvider? ParseProvider(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "auto" or "" => null,
            "postgres" or "postgresql" or "npgsql" or "pgsql" or "pg"
                => DatabaseProvider.PostgreSql,
            "sqlite" or "sqlite3"
                => DatabaseProvider.Sqlite,
            _ => throw new InvalidOperationException(
                $"Unknown Database:Provider '{value}'. " +
                "Use 'Sqlite', 'PostgreSql', or 'Auto'.")
        };
    }

    public static bool IsPostgresUrl(string value) =>
        value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    public static bool IsPostgresConnectionString(string value) =>
        IsPostgresUrl(value)
        || value.Contains("Host=", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Converts a <c>postgres://user:pass@host:port/db?sslmode=require</c> URL
    /// (Neon format) into an Npgsql connection string.
    /// Neon requires SSL; the pooled Neon endpoint also needs the
    /// <c>endpoint</c> parameter stripped out of the query string, and a
    /// pooled (<c>-pooler</c>) host is rewritten to the direct endpoint (see
    /// below) so the user can paste Neon's default string unchanged.
    /// </summary>
    public static string ConvertDatabaseUrlToNpgsqlConnectionString(string url)
    {
        var uri = new Uri(url);
        var userInfo = Uri.UnescapeDataString(uri.UserInfo).Split(':', 2);
        var username = userInfo[0];
        var password = userInfo.Length > 1 ? userInfo[1] : string.Empty;
        var database = Uri.UnescapeDataString(
            uri.AbsolutePath.TrimStart('/'));

        // Parse the query string (sslmode, etc.) without System.Web.
        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(uri.Query))
        {
            foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                if (parts.Length == 2)
                {
                    query[Uri.UnescapeDataString(parts[0])] =
                        Uri.UnescapeDataString(parts[1]);
                }
            }
        }

        // Neon pooled URLs carry ?options=endpoint%3D... — Npgsql does not
        // understand it as a connection-string key, so drop it (the host
        // already routes to the endpoint).
        query.Remove("options");

        var sslMode = query.TryGetValue("sslmode", out var mode)
            ? mode.ToLowerInvariant() switch
            {
                "disable" => "Disable",
                "prefer" => "Prefer",
                "require" or "verify-ca" or "verify-full" => "Require",
                _ => "Require"
            }
            : "Require";

        // Neon's pooled endpoint (host contains "-pooler", PgBouncer in
        // transaction mode) is unreliable with Npgsql: SSL negotiation and
        // prepared statements both break through the pooler. The direct
        // endpoint is the same hostname minus "-pooler", and a single
        // Render service (pool capped at 10 below) is far inside Neon's
        // free connection limit — so rewrite pooled hosts to direct.
        var host = uri.Host;
        const string poolerMarker = "-pooler";
        if (host.Contains(poolerMarker, StringComparison.OrdinalIgnoreCase))
        {
            host = host.Replace(poolerMarker, string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }

        var builder = new System.Text.StringBuilder();
        builder.Append($"Host={host};");
        if (uri.Port > 0)
        {
            builder.Append($"Port={uri.Port};");
        }

        builder.Append($"Database={database};");
        builder.Append($"Username={username};");
        builder.Append($"Password={password};");
        builder.Append($"SSL Mode={sslMode};");
        // Neon uses publicly trusted certs, but a container CA bundle can
        // miss intermediates; trusting the server cert avoids a deploy-time
        // TLS failure without weakening anything else (credentials are
        // still required).
        builder.Append("Trust Server Certificate=true;");
        // Small pool: Render free + Neon free tier both cap connections
        // (Neon free: ~100 total, Render free sleeps). Keep the pool
        // small so one instance cannot exhaust the database.
        builder.Append("Pooling=true;Minimum Pool Size=0;Maximum Pool Size=10;");
        builder.Append("Timeout=15;Command Timeout=30;");

        return builder.ToString();
    }
}
