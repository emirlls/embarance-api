using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Members;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Members;

/// <summary>The current organization's members. Accounts themselves (password, e-mail) stay with their owners.</summary>
public interface IMemberAppService : IApplicationService
{
    Task<PagedResultDto<MemberDto>> GetListAsync(MemberListInput input, CancellationToken cancellationToken = default);

    Task<MemberDto> CreateAccountAsync(MemberAccountCreateDto input, CancellationToken cancellationToken = default);

    Task<MemberDto> AddAsync(MemberAddDto input, CancellationToken cancellationToken = default);

    Task<MemberDto> ChangeRoleAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default);

    Task<MemberDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MemberDto> ActivateAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default);
}
