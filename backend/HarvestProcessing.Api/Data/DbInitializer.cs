using System.Data;
using System.Text.Json;
using HarvestProcessing.Api.Models;
using HarvestProcessing.Api.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Data;

/// <summary>
/// Creates the SQLite schema and seeds initial roles, users, 6 agricultural groups, members, and sample transactions.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db, bool seedSampleTransactions = true)
    {
        await MigrateDatabaseAsync(db);

        if (await db.Roles.AnyAsync())
        {
            // Upgrade untouched seeded roles when new permission keys are introduced.
            // Customized role matrices are deliberately left unchanged.
            var upgradeRoleNames = new[]
            {
                RoleNames.SystemAdministrator,
                RoleNames.Supervisor
            };
            var existingRoles = await db.Roles
                .Where(r => upgradeRoleNames.Contains(r.RoleName))
                .ToListAsync();
            var changed = false;

            foreach (var role in existingRoles)
            {
                var current = new HashSet<string>(
                    JsonSerializer.Deserialize<string[]>(role.PermissionsJson) ?? [],
                    StringComparer.OrdinalIgnoreCase);
                var expected = new HashSet<string>(
                    Permissions.DefaultRolePermissions[role.RoleName],
                    StringComparer.OrdinalIgnoreCase);
                var legacy = new HashSet<string>(expected, StringComparer.OrdinalIgnoreCase);
                legacy.Remove(Permissions.ProcessingEdit);

                if (current.SetEquals(legacy))
                {
                    role.PermissionsJson = JsonSerializer.Serialize(expected.OrderBy(p => p));
                    changed = true;
                }
            }

            if (changed)
            {
                await db.SaveChangesAsync();
            }

            return;
        }

        // 1. Seed Roles
        var roleDefinitions = new (string Name, string Desc)[]
        {
            (RoleNames.SystemAdministrator, "Manage users, groups, system settings, and permissions."),
            (RoleNames.HarvestRegistrar, "Register daily harvested quantities for a group."),
            (RoleNames.ProcessingRegistrar, "Record cleaning and sorting results for a harvest record."),
            (RoleNames.Supervisor, "Review harvest and processing records and follow up on exceptions."),
            (RoleNames.Management, "View dashboards, production summaries, and group performance reports.")
        };

        var roles = roleDefinitions.Select(rd => new Role
        {
            RoleName = rd.Name,
            Description = rd.Desc,
            PermissionsJson = JsonSerializer.Serialize(Permissions.DefaultRolePermissions[rd.Name])
        }).ToList();

        db.Roles.AddRange(roles);
        await db.SaveChangesAsync();

        var roleMap = roles.ToDictionary(r => r.RoleName, r => r.RoleId);

        // 2. Seed Users (default password for demo environment: Harvest@2026)
        var hasher = new PasswordHasher<User>();
        var userSpecs = new (string Username, string FullName, string RoleName)[]
        {
            ("admin", "Abebe Bikila (System Admin)", RoleNames.SystemAdministrator),
            ("harvester", "Tigist Alemu (Harvest Registrar)", RoleNames.HarvestRegistrar),
            ("processor", "Dawit Tesfaye (Processing Registrar)", RoleNames.ProcessingRegistrar),
            ("supervisor", "Mekdes Hailu (Supervisor)", RoleNames.Supervisor),
            ("manager", "Yohannes Girma (Management)", RoleNames.Management)
        };

        var users = new List<User>();
        foreach (var spec in userSpecs)
        {
            var user = new User
            {
                Username = spec.Username,
                FullName = spec.FullName,
                IsActive = true
            };
            user.PasswordHash = hasher.HashPassword(user, "Harvest@2026");
            users.Add(user);
        }

        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        for (int i = 0; i < userSpecs.Length; i++)
        {
            db.UserRoles.Add(new UserRole
            {
                UserId = users[i].UserId,
                RoleId = roleMap[userSpecs[i].RoleName]
            });
        }
        await db.SaveChangesAsync();

        // 3. Seed 6 Initial Agricultural Groups & Members (no individual productivity tracked)
        var groupSpecs = new (string Code, string Name, string Desc, string[] Members)[]
        {
            ("GRP-01", "Green Valley Growers", "Highland basil & mint collective (Zone A)", ["Almaz Tadesse", "Kebede Worku", "Sara Mohammed", "Getachew Negash"]),
            ("GRP-02", "Highland Herb Collective", "Rosemary & thyme cultivation group (Zone B)", ["Hanna Bekele", "Samuel Desta", "Rahel Solomon", "Biruk Lemma"]),
            ("GRP-03", "Sunrise Botanicals Group", "Chamomile & lemon balm producers (Zone C)", ["Meron Fekadu", "Elias Kassa", "Belen Assefa", "Tewodros Ayele"]),
            ("GRP-04", "Riverbend Spice & Herb", "Oregano & coriander harvest team (Zone D)", ["Selamawit Demissie", "Nahom Berhane", "Kidist Mulugeta", "Daniel Abate"]),
            ("GRP-05", "Emerald Terrace Cooperative", "Organic sage & lavender growers (Zone E)", ["Frehiwot Gebre", "Henok Shiferaw", "Liya Teferi", "Yared Kassahun"]),
            ("GRP-06", "Meadow Crest Farmers", "Peppermint & parsley agricultural group (Zone F)", ["Bethelhem Abera", "Mikias Zewdu", "Nardos Mengistu", "Robel Endale"])
        };

        var groups = new List<AgriculturalGroup>();
        foreach (var gs in groupSpecs)
        {
            var group = new AgriculturalGroup
            {
                GroupCode = gs.Code,
                GroupName = gs.Name,
                Description = gs.Desc,
                IsActive = true
            };
            for (int mIdx = 0; mIdx < gs.Members.Length; mIdx++)
            {
                group.Members.Add(new Member
                {
                    FullName = gs.Members[mIdx],
                    MemberCode = $"{gs.Code}-M{(mIdx + 1):D2}",
                    Phone = $"+251-911-{(groups.Count + 1) * 100 + mIdx:D4}",
                    IsActive = true
                });
            }
            groups.Add(group);
        }

        db.Groups.AddRange(groups);
        await db.SaveChangesAsync();

        if (!seedSampleTransactions)
        {
            return;
        }

        // 4. Seed realistic harvest & processing data across the 6 groups
        var harvesterId = users.First(u => u.Username == "harvester").UserId;
        var processorId = users.First(u => u.Username == "processor").UserId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var harvestSeeds = new (int GroupIdx, int DaysAgo, decimal TotalKg, string Notes, (decimal Clean, decimal Rejected, string? Reason)[] Batches)[]
        {
            (0, 6, 120m, "Morning basil harvest", [(84m, 36m, "Stem & soil residue")]),
            (1, 5, 95m, "Rosemary trimmings batch", [(72m, 23m, "Woody stems & discoloration")]),
            (2, 4, 140m, "Chamomile flowers harvest", [(98m, 42m, "Moisture damage & weeds")]),
            (3, 3, 80m, "Coriander leaf harvest", [(40m, 10m, "Wilted leaves")]), // Partially processed (50/80)
            (4, 2, 110m, "Sage & lavender harvest", [(88m, 22m, "Foreign matter & dust")]),
            (5, 1, 75m, "Peppermint afternoon cut", [(54m, 21m, "Yellowing foliage")]),
            (0, 0, 50m, "Example reconciled daily harvest", [(30m, 20m, "Dirty / soil-stained herbs")]),
            (1, 0, 65m, "Pending cleaning batch", []), // Pending (0/65)
            (2, 0, 85m, "Afternoon chamomile delivery", []) // Pending (0/85)
        };

        int hSeq = 1;
        int pSeq = 1;
        foreach (var seed in harvestSeeds)
        {
            var hDate = today.AddDays(-seed.DaysAgo);
            var harvest = new HarvestRecord
            {
                TransactionRef = $"HRV-{hDate:yyyyMMdd}-{hSeq:D4}",
                GroupId = groups[seed.GroupIdx].GroupId,
                RecordedByUserId = harvesterId,
                HarvestDate = hDate,
                TotalKg = seed.TotalKg,
                Notes = seed.Notes,
                CreatedAt = DateTime.UtcNow.AddDays(-seed.DaysAgo)
            };
            db.HarvestRecords.Add(harvest);
            await db.SaveChangesAsync();
            hSeq++;

            foreach (var batch in seed.Batches)
            {
                var pDate = hDate;
                var proc = new ProcessingRecord
                {
                    ProcessingRef = $"PRC-{pDate:yyyyMMdd}-{pSeq:D4}",
                    HarvestId = harvest.HarvestId,
                    RecordedByUserId = processorId,
                    ProcessingDate = pDate,
                    CleanKg = batch.Clean,
                    RejectedKg = batch.Rejected,
                    RejectionReason = batch.Rejected > 0 ? batch.Reason : null,
                    IsDiscarded = batch.Rejected > 0,
                    DisposalDate = batch.Rejected > 0 ? pDate : null,
                    DisposalNotes = batch.Rejected > 0 ? "Composted / permanently discarded from usable inventory" : null,
                    CreatedAt = DateTime.UtcNow.AddDays(-seed.DaysAgo).AddHours(3)
                };
                db.ProcessingRecords.Add(proc);
                pSeq++;
            }
            await db.SaveChangesAsync();
        }

        db.AuditLogs.Add(new AuditLog
        {
            UserId = users[0].UserId,
            Username = users[0].Username,
            Action = "SYSTEM_SEED",
            EntityName = "System",
            EntityId = "INIT",
            Details = "Initialized 5 roles, 6 agricultural groups, members, and baseline harvest/processing records.",
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static async Task MigrateDatabaseAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite())
        {
            await db.Database.MigrateAsync();
            return;
        }

        var migrations = db.Database.GetMigrations().ToList();
        if (migrations.Count == 0)
        {
            throw new InvalidOperationException("No EF Core migrations were found for AppDbContext.");
        }

        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var schemaCommand = connection.CreateCommand();
            schemaCommand.CommandText = """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table'
                  AND name IN (
                    'Groups', 'Roles', 'Users', 'Members',
                    'AuditLogs', 'HarvestRecords', 'UserRoles', 'ProcessingRecords'
                  );
                """;
            var existingTableCount = Convert.ToInt32(await schemaCommand.ExecuteScalarAsync());

            await using var historyCommand = connection.CreateCommand();
            historyCommand.CommandText = """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table' AND name = '__EFMigrationsHistory';
                """;
            var hasMigrationHistory = Convert.ToInt32(await historyCommand.ExecuteScalarAsync()) > 0;

            if (!hasMigrationHistory && existingTableCount > 0)
            {
                if (existingTableCount != 8)
                {
                    throw new InvalidOperationException(
                        "The SQLite database contains a partial legacy schema and cannot be baselined automatically.");
                }

                await using var baselineCommand = connection.CreateCommand();
                baselineCommand.CommandText = """
                    CREATE TABLE "__EFMigrationsHistory" (
                        "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                        "ProductVersion" TEXT NOT NULL
                    );
                    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                    VALUES ($migrationId, $productVersion);
                    """;

                var migrationParameter = baselineCommand.CreateParameter();
                migrationParameter.ParameterName = "$migrationId";
                migrationParameter.Value = migrations[0];
                baselineCommand.Parameters.Add(migrationParameter);

                var versionParameter = baselineCommand.CreateParameter();
                versionParameter.ParameterName = "$productVersion";
                versionParameter.Value =
                    typeof(DbContext).Assembly.GetName().Version?.ToString(3) ?? "10.0.0";
                baselineCommand.Parameters.Add(versionParameter);

                await baselineCommand.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }

        await db.Database.MigrateAsync();
    }
}
