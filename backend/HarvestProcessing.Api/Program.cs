using System.Text;
using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Security;
using HarvestProcessing.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Database: SQLite locally, PostgreSQL (Neon) in the cloud.
// DATABASE_URL (postgres://...) wins; otherwise Database:Provider /
// DATABASE_PROVIDER, otherwise auto-detected from the connection string.
// See Data/DatabaseProvider.cs.
var (databaseProvider, connectionString) = DatabaseOptions.Resolve(builder.Configuration);

if (databaseProvider == DatabaseProvider.PostgreSql)
{
    // Controllers / services inject AppDbContext; give them the Postgres
    // context (same models, Postgres migrations + snapshot).
    builder.Services.AddDbContext<PostgresAppDbContext>((_, options) =>
        options.UseNpgsql(connectionString));
    builder.Services.AddScoped<AppDbContext>(services =>
        services.GetRequiredService<PostgresAppDbContext>());
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connectionString));
}

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AuditService>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? JwtTokenService.DefaultDevKey;
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "HarvestProcessing.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "HarvestProcessing.Client";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// CORS: localhost by default for local development, plus any origins
// from configuration. In production set Cors:AllowedOrigins
// (Cors__AllowedOrigins on Render) to a comma-separated list containing
// the Vercel frontend URL, e.g.
// https://harvest-collection.vercel.app — otherwise the browser blocks
// every API call from the deployed frontend. Jwt:Key is read from
// configuration the same way (Jwt__Key on Render); the dev secret in
// appsettings.json is only a local fallback.
var allowedOriginsSetting = builder.Configuration["Cors:AllowedOrigins"]
    ?? builder.Configuration["AllowedOrigins"]
    ?? string.Empty;
var allowedOrigins = allowedOriginsSetting
    .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Where(origin => !string.Equals(origin, "*", StringComparison.Ordinal))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .Append("http://localhost:3000")
    .Append("http://127.0.0.1:3000")
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbInitializer.InitializeAsync(db);
}

app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy", utc = DateTime.UtcNow }));
app.MapControllers();

app.Run();

public partial class Program;
