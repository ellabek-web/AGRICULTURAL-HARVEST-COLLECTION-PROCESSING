using HarvestProcessing.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// EF Core SQLite database context for Agricultural Harvest Collection & Processing.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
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
                .HasFilter("\"IsGroupLeader\" = 1")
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
