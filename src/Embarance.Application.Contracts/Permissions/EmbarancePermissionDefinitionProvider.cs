using Embarance.Localization;
using Embarance.Permissions.AuditLogs;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Embarance.Permissions.Members;
using Embarance.Permissions.Platform;
using Embarance.Permissions.Reports;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Embarance.Permissions;

/// <summary>
/// Claim, document, audit and report permissions are tenant-side: claim data only exists inside a tenant, so the
/// platform (host) never holds them. Platform permissions are host-side and never exist inside a tenant.
/// </summary>
public class EmbarancePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var claims = context.AddGroup(ClaimPermissions.GroupName, L(ClaimPermissions.GroupName));
        var claimsDefault = Add(claims, ClaimPermissions.Default);
        AddChild(claimsDefault, ClaimPermissions.ViewAll);
        AddChild(claimsDefault, ClaimPermissions.Create);
        AddChild(claimsDefault, ClaimPermissions.Update);
        AddChild(claimsDefault, ClaimPermissions.Assign);
        AddChild(claimsDefault, ClaimPermissions.ChangeStatus);
        AddChild(claimsDefault, ClaimPermissions.ReviewFindings);
        AddChild(claimsDefault, ClaimPermissions.ManageRequirements);
        AddChild(claimsDefault, ClaimPermissions.AddNotes);
        AddChild(claimsDefault, ClaimPermissions.ManageTasks);

        var documents = context.AddGroup(DocumentPermissions.GroupName, L(DocumentPermissions.GroupName));
        var documentsDefault = Add(documents, DocumentPermissions.Default);
        AddChild(documentsDefault, DocumentPermissions.Upload);
        AddChild(documentsDefault, DocumentPermissions.Download);
        AddChild(documentsDefault, DocumentPermissions.Classify);
        AddChild(documentsDefault, DocumentPermissions.Reject);
        AddChild(documentsDefault, DocumentPermissions.Archive);
        AddChild(documentsDefault, DocumentPermissions.Reprocess);
        AddChild(documentsDefault, DocumentPermissions.ViewSensitiveData);
        AddChild(documentsDefault, DocumentPermissions.ReviewFields);

        var auditLogs = context.AddGroup(AuditLogPermissions.GroupName, L(AuditLogPermissions.GroupName));
        Add(auditLogs, AuditLogPermissions.Default);

        var reports = context.AddGroup(ReportPermissions.GroupName, L(ReportPermissions.GroupName));
        Add(reports, ReportPermissions.Default);

        var members = context.AddGroup(MemberPermissions.GroupName, L(MemberPermissions.GroupName));
        AddChild(Add(members, MemberPermissions.Default), MemberPermissions.Manage);

        var platform = context.AddGroup(PlatformPermissions.GroupName, L(PlatformPermissions.GroupName));
        platform.AddPermission(PlatformPermissions.Settings, L(PlatformPermissions.Settings), MultiTenancySides.Host);
        platform.AddPermission(PlatformPermissions.Overview, L(PlatformPermissions.Overview), MultiTenancySides.Host);
        platform.AddPermission(PlatformPermissions.Organizations, L(PlatformPermissions.Organizations), MultiTenancySides.Host);
        platform.AddPermission(PlatformPermissions.Users, L(PlatformPermissions.Users), MultiTenancySides.Host)
            .AddChild(PlatformPermissions.UsersManage, L(PlatformPermissions.UsersManage), MultiTenancySides.Host);
        platform.AddPermission(PlatformPermissions.Analytics, L(PlatformPermissions.Analytics), MultiTenancySides.Host);
        platform.AddPermission(PlatformPermissions.VisitOrganizations, L(PlatformPermissions.VisitOrganizations), MultiTenancySides.Host);
    }

    private static PermissionDefinition Add(PermissionGroupDefinition group, string name)
        => group.AddPermission(name, L(name), MultiTenancySides.Tenant);

    private static void AddChild(PermissionDefinition parent, string name)
        => parent.AddChild(name, L(name), MultiTenancySides.Tenant);

    private static LocalizableString L(string name) => LocalizableString.Create<EmbaranceResource>($"Permission:{name}");
}
