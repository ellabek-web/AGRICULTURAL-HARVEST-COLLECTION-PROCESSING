using HarvestProcessing.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// EF Core database context for Agricultural Harvest Collection &amp; Processing.
///
/// This is the SQLite context: its migrations live in
/// <c>Data/Migrations</c> and are untouched by the cloud deployment.
/// <see cref="PostgresAppDbContext"/> is the PostgreSQL flavour (Neon),
/// with its own migrations in <c>Data/Migrations/Postgres</c> and its own
/// snapshot, because EF Core keeps one provider-specific snapshot per
/// context type.
/// </summary>
public class AppDbContext(DbContextOptions options) : DbContext(options)
{
    // Non-generic DbContextOptions on purpose: the provider-specific
    // derived context (PostgresAppDbContext) passes its own typed
    // options straight through. Tests keep passing
    // DbContextOptions<AppDbContext> -- it derives from DbContextOptions.

    // True when the model is being built for PostgreSQL. Used to keep
    // SQLite-only SQL out of the Postgres model. (Database.ProviderName is
    // set by the time OnModelCreating runs, for design-time, runtime and
    // test builds alike.)
    private bool IsPostgreSql =>
        Database.ProviderName?.Contains(
            "Npgsql", StringComparison.OrdinalIgnoreCase) == true;

    // Filter for the "at most one group leader per group" unique index.
    // SQLite stores booleans as 0/1, PostgreSQL has a real boolean type,
    // so the same index needs different filter SQL per provider.
    private string GroupLeaderFilter => IsPostgreSql
        ? "\"IsGroupLeader\""
        : "\"IsGroupLeader\" = 1";
    public DbSet<AgriculturalGroup> Groups => Set<AgriculturalGroup>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<HarvestRecord> HarvestRecords => Set<HarvestRecord>();
    public DbSet<ProcessingRecord> ProcessingRecords => Set<ProcessingRecord>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AgriculturalGroup>(entity =>
        {
            entity.HasKey(g => g.GroupId);
            entity.HasIndex(g => g.GroupCode).IsUnique();
            entity.HasIndex(g => g.GroupName).IsUnique();
        });

        modelBuilder.Entity<Member>(entity =>
        {
            entity.HasKey(m => m.MemberId);
            entity.HasIndex(m => new { m.GroupId, m.IsGroupLeader })
                .HasFilter(GroupLeaderFilter)
                .IsUnique();
            entity.HasOne(m => m.Group)
                .WithMany(g => g.Members)
                .HasForeignKey(m => m.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(r => r.RoleId);
            entity.HasIndex(r => r.RoleName).IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });
            entity.HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HarvestRecord>(entity =>
        {
            entity.HasKey(h => h.HarvestId);
            entity.HasIndex(h => h.TransactionRef).IsUnique();
            entity.HasIndex(h => new { h.GroupId, h.HarvestDate });
            entity.Property(h => h.TotalKg).HasPrecision(18, 2);

            entity.HasOne(h => h.Group)
                .WithMany(g => g.HarvestRecords)
                .HasForeignKey(h => h.GroupId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.RecordedByUser)
                .WithMany()
                .HasForeignKey(h => h.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProcessingRecord>(entity =>
        {
            entity.HasKey(p => p.ProcessingId);
            entity.HasIndex(p => p.ProcessingRef).IsUnique();
            entity.HasIndex(p => p.ProcessingDate);
            entity.Property(p => p.CleanKg).HasPrecision(18, 2);
            entity.Property(p => p.RejectedKg).HasPrecision(18, 2);

            entity.HasOne(p => p.Harvest)
                .WithMany(h => h.ProcessingRecords)
                .HasForeignKey(p => p.HarvestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.RecordedByUser)
                .WithMany()
                .HasForeignKey(p => p.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.LogId);
            entity.HasIndex(a => a.CreatedAt);
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
