using Volo.Abp.AuditLogging;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace Embarance.EntityFrameworkCore;

/// <summary>
/// ABP module tables without the "Abp" prefix (snake-cased afterwards): users, roles, tenants, audit_logs,
/// permission_grants ... OpenIddict keeps its own prefix so its generic names stay recognisable.
/// </summary>
public static class ModuleTablePrefixes
{
    /// <summary>Must run before the first model is built; the DbContext calls it from its static constructor.</summary>
    public static void Apply()
    {
        AbpCommonDbProperties.DbTablePrefix = string.Empty;
        AbpIdentityDbProperties.DbTablePrefix = string.Empty;
        AbpPermissionManagementDbProperties.DbTablePrefix = string.Empty;
        AbpSettingManagementDbProperties.DbTablePrefix = string.Empty;
        AbpTenantManagementDbProperties.DbTablePrefix = string.Empty;
        AbpAuditLoggingDbProperties.DbTablePrefix = string.Empty;
        AbpOpenIddictDbProperties.DbTablePrefix = "Openiddict";
    }
}
