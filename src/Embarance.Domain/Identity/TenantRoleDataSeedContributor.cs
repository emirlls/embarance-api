using System;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Permissions.Roles;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;

namespace Embarance.Identity;

/// <summary>
/// Gives every tenant the Embarance roles with their permission presets when the tenant is created (and on every
/// later seed run, which only adds what is missing). The host has no claim data and gets no roles.
/// </summary>
public class TenantRoleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;

    public TenantRoleDataSeedContributor(
        IIdentityRoleRepository roleRepository,
        IdentityRoleManager roleManager,
        IPermissionDataSeeder permissionDataSeeder,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant
    )
    {
        _roleRepository = roleRepository;
        _roleManager = roleManager;
        _permissionDataSeeder = permissionDataSeeder;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not { } tenantId)
        {
            return;
        }

        using (_currentTenant.Change(tenantId))
        {
            foreach (var role in Enum.GetValues<EmbaranceRole>())
            {
                var roleName = role.ToString();
                await EnsureRoleAsync(roleName, tenantId);
                await _permissionDataSeeder.SeedAsync(
                    RolePermissionValueProvider.ProviderName, roleName, RolePermissionPresets.GetPermissions(role), tenantId);
            }
        }
    }

    private async Task EnsureRoleAsync(string roleName, Guid tenantId)
    {
        if (await _roleRepository.FindByNormalizedNameAsync(_roleManager.NormalizeKey(roleName)) is not null)
        {
            return;
        }

        (await _roleManager.CreateAsync(new Volo.Abp.Identity.IdentityRole(_guidGenerator.Create(), roleName, tenantId) { IsPublic = true }))
            .CheckErrors();
    }
}
