namespace HarvestProcessing.Api.Security;

/// <summary>
/// Canonical role names and permission keys for configurable RBAC.
/// </summary>
public static class RoleNames
{
    public const string SystemAdministrator = "System Administrator";
    public const string HarvestRegistrar = "Harvest Registrar";
    public const string ProcessingRegistrar = "Processing Registrar";
    public const string Supervisor = "Supervisor";
    public const string Management = "Management";
}

/// <summary>
/// Granular permission keys assignable to roles.
/// </summary>
public static class Permissions
{
    public const string GroupsView = "groups.view";
    public const string GroupsManage = "groups.manage";
    public const string MembersView = "members.view";
    public const string MembersManage = "members.manage";
    public const string HarvestView = "harvest.view";
    public const string HarvestCreate = "harvest.create";
    public const string HarvestEdit = "harvest.edit";
    public const string ProcessingView = "processing.view";
    public const string ProcessingCreate = "processing.create";
    public const string ProcessingEdit = "processing.edit";
    public const string RejectionsView = "rejections.view";
    public const string ReportsView = "reports.view";
    public const string ReportsExport = "reports.export";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string AuditView = "audit.view";

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        new(GroupsView, "View Groups", "View agricultural group list and details"),
        new(GroupsManage, "Manage Groups", "Create, edit, and activate/deactivate groups"),
        new(MembersView, "View Members", "View group member rosters"),
        new(MembersManage, "Manage Members", "Add, edit, and activate/deactivate group members"),
        new(HarvestView, "View Harvests", "View harvest registration history and pending queue"),
        new(HarvestCreate, "Register Harvests", "Record daily group harvest transactions"),
        new(HarvestEdit, "Edit Harvests", "Update existing harvest records"),
        new(ProcessingView, "View Processing", "View cleaning, sorting, and processing history"),
        new(ProcessingCreate, "Register Processing", "Record clean and rejected quantities for harvests"),
        new(ProcessingEdit, "Edit Processing", "Correct existing cleaning and sorting records"),
        new(RejectionsView, "View Rejections", "View rejected and discarded herb history"),
        new(ReportsView, "View Reports", "View dashboards, production reports, and group comparisons"),
        new(ReportsExport, "Export Reports", "Export production reports to CSV"),
        new(UsersManage, "Manage Users", "Create, edit, deactivate users and assign roles"),
        new(RolesManage, "Manage Roles & Permissions", "Configure role permission matrices"),
        new(AuditView, "View Audit Logs", "Inspect user activity and transaction audit trails")
    ];

    public static IReadOnlyDictionary<string, string[]> DefaultRolePermissions { get; } =
        new Dictionary<string, string[]>
        {
            [RoleNames.SystemAdministrator] =
            [
                GroupsView, GroupsManage, MembersView, MembersManage,
                HarvestView, HarvestCreate, HarvestEdit,
                ProcessingView, ProcessingCreate, ProcessingEdit, RejectionsView,
                ReportsView, ReportsExport, UsersManage, RolesManage, AuditView
            ],
            [RoleNames.HarvestRegistrar] =
            [
                GroupsView, MembersView, HarvestView, HarvestCreate, ReportsView
            ],
            [RoleNames.ProcessingRegistrar] =
            [
                GroupsView, HarvestView, ProcessingView, ProcessingCreate, RejectionsView, ReportsView
            ],
            [RoleNames.Supervisor] =
            [
                GroupsView, MembersView, HarvestView, HarvestEdit,
                ProcessingView, ProcessingEdit, RejectionsView, ReportsView, ReportsExport, AuditView
            ],
            [RoleNames.Management] =
            [
                GroupsView, MembersView, HarvestView, ProcessingView,
                RejectionsView, ReportsView, ReportsExport, AuditView
            ]
        };
}

public record PermissionDefinition(string Key, string Label, string Description);
