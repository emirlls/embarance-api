using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Members;
using Embarance.Identity;
using Embarance.Permissions.Members;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace Embarance.Services.Members;

/// <summary>
/// The current organization's members. An account can belong to other organizations too, so only its membership
/// here is changed: its password and e-mail address stay with the account's owner.
/// </summary>
[Authorize(MemberPermissions.Default)]
public class MemberAppService : EmbaranceAppService, IMemberAppService
{
    private readonly IOrganizationMembershipRepository _membershipRepository;
    private readonly IPlatformAccountDirectory _accounts;
    private readonly MembershipManager _membershipManager;
    private readonly IMemberMailer _memberMailer;

    public MemberAppService(
        IOrganizationMembershipRepository membershipRepository,
        IPlatformAccountDirectory accounts,
        MembershipManager membershipManager,
        IMemberMailer memberMailer)
    {
        _membershipRepository = membershipRepository;
        _accounts = accounts;
        _membershipManager = membershipManager;
        _memberMailer = memberMailer;
    }

    public async Task<PagedResultDto<MemberDto>> GetListAsync(MemberListInput input, CancellationToken cancellationToken = default)
    {
        EnsureOrganization();
        var memberships = await _membershipRepository.GetListAsync(cancellationToken: cancellationToken);
        var accounts = await GetAccountsAsync(memberships.Select(m => m.UserId).ToList());
        var filter = input.Filter?.Trim();
        var members = memberships
            .Where(m => accounts.ContainsKey(m.UserId))
            .Select(m => ToDto(m, accounts[m.UserId]))
            .Where(m => string.IsNullOrEmpty(filter) || Matches(m, filter))
            .OrderByDescending(m => m.IsActive)
            .ThenBy(m => m.UserName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new PagedResultDto<MemberDto>(members.Count, members.Skip(input.SkipCount).Take(input.MaxResultCount).ToList());
    }

    [Authorize(MemberPermissions.Manage)]
    public async Task<MemberDto> CreateAccountAsync(MemberAccountCreateDto input, CancellationToken cancellationToken = default)
    {
        EnsureOrganization();
        var account = await _accounts.CreateAsync(new NewAccount(input.UserName, input.Email, input.Password, input.Name, input.Surname));
        var membership = await _membershipManager.AddAsync(account.Id, input.Role, cancellationToken);
        WelcomeAfterSaving(account, membership, isNewAccount: true);
        return ToDto(membership, account);
    }

    [Authorize(MemberPermissions.Manage)]
    public async Task<MemberDto> AddAsync(MemberAddDto input, CancellationToken cancellationToken = default)
    {
        EnsureOrganization();
        var account = await _accounts.FindAsync(input.UserNameOrEmail)
            ?? throw new BusinessException(ExceptionCodes.Account.NotFound);
        var membership = await _membershipManager.AddAsync(account.Id, input.Role, cancellationToken);
        WelcomeAfterSaving(account, membership, isNewAccount: false);
        return ToDto(membership, account);
    }

    [Authorize(MemberPermissions.Manage)]
    public async Task<MemberDto> ChangeRoleAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default)
    {
        var membership = await GetMembershipAsync(id, cancellationToken);
        await _membershipManager.ChangeRoleAsync(membership, input.Role, CurrentUser.GetId(), cancellationToken);
        return await ToDtoAsync(membership);
    }

    [Authorize(MemberPermissions.Manage)]
    public async Task<MemberDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var membership = await GetMembershipAsync(id, cancellationToken);
        await _membershipManager.DeactivateAsync(membership, CurrentUser.GetId(), cancellationToken);
        return await ToDtoAsync(membership);
    }

    [Authorize(MemberPermissions.Manage)]
    public async Task<MemberDto> ActivateAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default)
    {
        var membership = await GetMembershipAsync(id, cancellationToken);
        if (membership.IsActive)
        {
            throw new BusinessException(ExceptionCodes.Membership.AlreadyMember);
        }

        await _membershipManager.ActivateAsync(membership, input.Role, cancellationToken);
        return await ToDtoAsync(membership);
    }

    private void EnsureOrganization()
    {
        if (CurrentTenant.Id is null)
        {
            throw new BusinessException(ExceptionCodes.Tenant.Required);
        }
    }

    /// <summary>The mail goes out only once the membership is committed, so a failed save never sends one.</summary>
    private void WelcomeAfterSaving(IdentityUser account, OrganizationMembership membership, bool isNewAccount)
    {
        var welcome = new MemberWelcome(
            account.Id,
            account.Email,
            account.UserName,
            account.Name,
            CurrentTenant.Name,
            membership.TenantId!.Value,
            membership.Role,
            AddedBy(),
            isNewAccount);
        UnitOfWorkManager.Current!.OnCompleted(() => _memberMailer.SendWelcomeAsync(welcome));
    }

    private string AddedBy()
    {
        var fullName = $"{CurrentUser.Name} {CurrentUser.SurName}".Trim();
        return fullName.Length > 0 ? fullName : CurrentUser.UserName ?? "";
    }

    private async Task<OrganizationMembership> GetMembershipAsync(Guid id, CancellationToken cancellationToken)
    {
        EnsureOrganization();
        return await _membershipRepository.FindAsync(id, includeDetails: false, cancellationToken)
            ?? throw new BusinessException(ExceptionCodes.Membership.NotFound);
    }

    private async Task<Dictionary<Guid, IdentityUser>> GetAccountsAsync(IReadOnlyCollection<Guid> userIds)
        => (await _accounts.GetListAsync(userIds)).ToDictionary(u => u.Id);

    private async Task<MemberDto> ToDtoAsync(OrganizationMembership membership)
        => ToDto(membership, (await GetAccountsAsync([membership.UserId]))[membership.UserId]);

    private static bool Matches(MemberDto member, string filter)
        => new[] { member.UserName, member.Name, member.Surname, member.Email }
            .Any(value => value?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true);

    private static MemberDto ToDto(OrganizationMembership membership, IdentityUser account) => new()
    {
        Id = membership.Id,
        UserId = membership.UserId,
        UserName = account.UserName,
        Name = account.Name,
        Surname = account.Surname,
        Email = account.Email,
        Role = membership.Role,
        IsActive = membership.IsActive,
        JoinedAt = membership.JoinedAt
    };
}
