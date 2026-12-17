using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Constants;
using Embarance.Dtos.Reviews;
using Embarance.Mappings;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Embarance.Reviews;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Services.Reviews;

[Authorize(ClaimPermissions.Default)]
public class ClaimNoteAppService : EmbaranceAppService, IClaimNoteAppService
{
    private readonly ClaimAccessGuard _accessGuard;
    private readonly IClaimNoteRepository _noteRepository;
    private readonly ClaimReviewManager _reviewManager;

    public ClaimNoteAppService(ClaimAccessGuard accessGuard, IClaimNoteRepository noteRepository, ClaimReviewManager reviewManager)
    {
        _accessGuard = accessGuard;
        _noteRepository = noteRepository;
        _reviewManager = reviewManager;
    }

    public async Task<ListResultDto<ClaimNoteDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var notes = await _noteRepository.GetByClaimAsync(claim.Id, cancellationToken: cancellationToken);
        var canViewSensitiveData = await CanViewSensitiveDataAsync();
        return new ListResultDto<ClaimNoteDto>(notes.Select(n => n.ToDto(canViewSensitiveData)).ToList());
    }

    [Authorize(ClaimPermissions.AddNotes)]
    public async Task<ClaimNoteDto> CreateAsync(Guid claimId, CreateClaimNoteDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var note = await _noteRepository.InsertAsync(_reviewManager.CreateNote(claim, input.Text), autoSave: true, cancellationToken);
        return note.ToDto(await CanViewSensitiveDataAsync());
    }

    [Authorize(ClaimPermissions.AddNotes)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var note = await _noteRepository.FindAsync(id, cancellationToken: cancellationToken)
                   ?? throw new BusinessException(ExceptionCodes.Note.NotFound);
        await _accessGuard.EnsureClaimVisibleAsync(note.ClaimFileId, ExceptionCodes.Note.NotFound, cancellationToken);

        note.EnsureAuthor(CurrentUser.Id);
        await _noteRepository.DeleteAsync(note, autoSave: true, cancellationToken);
    }

    private Task<bool> CanViewSensitiveDataAsync() => AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData);
}
