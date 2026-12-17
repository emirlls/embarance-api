using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Embarance.Identity;

/// <summary>Gives every active member the permissions their role has now (a new feature's permission, say).</summary>
public class MembershipPermissionSynchronizer : ITransientDependency
{
    private readonly IOrganizationMembershipRepository _membershipRepository;
    private readonly IMembershipPermissionGrantor _permissionGrantor;

    public MembershipPermissionSynchronizer(IOrganizationMembershipRepository membershipRepository, IMembershipPermissionGrantor permissionGrantor)
    {
        _membershipRepository = membershipRepository;
        _permissionGrantor = permissionGrantor;
    }

    /// <returns>How many memberships were brought up to date.</returns>
    public async Task<int> SyncAsync()
    {
        var memberships = await _membershipRepository.GetAllActiveAsync();
        foreach (var membership in memberships)
        {
            await _permissionGrantor.GrantAsync(membership.TenantId!.Value, membership.UserId, membership.Role);
        }

        return memberships.Count;
    }
}
