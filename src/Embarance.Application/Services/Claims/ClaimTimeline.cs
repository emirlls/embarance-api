using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Dtos.Claims;
using Embarance.Enums;
using Embarance.Findings;
using Embarance.Mappings;
using Embarance.Reviews;
using Volo.Abp.DependencyInjection;

namespace Embarance.Services.Claims;

/// <summary>
/// Everything that happened on a claim, from the records that hold it: status changes, uploads, rejections, completed
/// document reviews, field and finding decisions, notes and tasks. Deleted notes stay stored but are not shown.
/// </summary>
public class ClaimTimeline : ITransientDependency
{
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly IFieldDecisionRepository _decisionRepository;
    private readonly IClaimFindingRepository _findingRepository;
    private readonly IClaimNoteRepository _noteRepository;
    private readonly IClaimTaskRepository _taskRepository;

    public ClaimTimeline(IClaimDocumentRepository documentRepository, IFieldDecisionRepository decisionRepository,
        IClaimFindingRepository findingRepository, IClaimNoteRepository noteRepository, IClaimTaskRepository taskRepository)
    {
        _documentRepository = documentRepository;
        _decisionRepository = decisionRepository;
        _findingRepository = findingRepository;
        _noteRepository = noteRepository;
        _taskRepository = taskRepository;
    }

    /// <param name="claim">The claim with its status history.</param>
    public async Task<List<ClaimTimelineEntryDto>> GetAsync(ClaimFile claim, bool canViewSensitiveData,
        CancellationToken cancellationToken = default)
    {
        var documents = await _documentRepository.GetListByClaimAsync(claim.Id, cancellationToken);
        var decisions = await _decisionRepository.GetByClaimAsync(claim.Id, cancellationToken);
        var findings = await _findingRepository.GetByClaimAsync(claim.Id, includeRetired: true, cancellationToken);
        var notes = await _noteRepository.GetByClaimAsync(claim.Id, cancellationToken: cancellationToken);
        var tasks = await _taskRepository.GetByClaimAsync(claim.Id, cancellationToken);
        string? Text(string? value) => ReviewMappings.Shown(value, false, canViewSensitiveData);

        return claim.StatusHistory.OrderBy(h => h.Id).Select(h => new ClaimTimelineEntryDto
            {
                At = h.ChangedAt, Type = TimelineEntryType.StatusChanged, UserId = h.ChangedByUserId, Text = Text(h.Note),
                FromStatus = h.FromStatus, ToStatus = h.ToStatus
            })
            .Concat(documents.SelectMany(d => Documents(d, Text)))
            .Concat(decisions.Select(d => new ClaimTimelineEntryDto
            {
                At = d.DecidedAt, Type = TimelineEntryType.FieldDecided, UserId = d.DecidedByUserId, Text = Text(d.Note),
                ClaimDocumentId = d.ClaimDocumentId, FieldKey = d.FieldKey, FieldDecision = d.Kind,
                Value = ReviewMappings.Shown(d.Value, d.IsSensitive && !canViewSensitiveData, canViewSensitiveData)
            }))
            .Concat(findings.SelectMany(f => f.ReviewHistory.Select(r => new ClaimTimelineEntryDto
            {
                At = r.At, Type = TimelineEntryType.FindingReviewed, UserId = r.UserId, Text = Text(r.Note),
                FindingId = f.Id, RuleCode = f.RuleCode, FieldKey = f.FieldKey, FindingReviewStatus = r.Status
            })))
            .Concat(notes.Select(n => new ClaimTimelineEntryDto
            {
                At = n.CreationTime, Type = TimelineEntryType.NoteAdded, UserId = n.CreatorId, Text = Text(n.Text), NoteId = n.Id
            }))
            .Concat(tasks.SelectMany(Tasks))
            .OrderBy(e => e.At)
            .ToList();
    }

    private static IEnumerable<ClaimTimelineEntryDto> Documents(ClaimDocument document, Func<string?, string?> text)
    {
        foreach (var version in document.Versions.OrderBy(v => v.VersionNumber))
        {
            yield return new ClaimTimelineEntryDto
            {
                At = version.UploadedAt, UserId = version.UploadedByUserId, ClaimDocumentId = document.Id,
                Type = version.VersionNumber == 1 ? TimelineEntryType.DocumentUploaded : TimelineEntryType.DocumentVersionUploaded,
                VersionNumber = version.VersionNumber, FileName = version.FileName
            };
        }

        if (document.ReviewCompletedAt is { } completedAt)
        {
            yield return new ClaimTimelineEntryDto
            {
                At = completedAt, Type = TimelineEntryType.DocumentReviewCompleted, UserId = document.ReviewCompletedByUserId,
                ClaimDocumentId = document.Id
            };
        }

        if (document.RejectedAt is { } rejectedAt)
        {
            yield return new ClaimTimelineEntryDto
            {
                At = rejectedAt, Type = TimelineEntryType.DocumentRejected, UserId = document.RejectedByUserId,
                ClaimDocumentId = document.Id, Text = text(document.RejectionReason)
            };
        }
    }

    private static IEnumerable<ClaimTimelineEntryDto> Tasks(ClaimTask task)
    {
        yield return new ClaimTimelineEntryDto
        {
            At = task.CreationTime, Type = TimelineEntryType.TaskCreated, UserId = task.CreatorId, Text = task.Title, TaskId = task.Id
        };
        if (task.ClosedAt is { } closedAt)
        {
            yield return new ClaimTimelineEntryDto
            {
                At = closedAt, UserId = task.ClosedByUserId, Text = task.Title, TaskId = task.Id,
                Type = task.Status == ClaimTaskStatus.Cancelled ? TimelineEntryType.TaskCancelled : TimelineEntryType.TaskCompleted
            };
        }
    }
}
