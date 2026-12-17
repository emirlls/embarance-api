using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Common;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Documents;

/// <summary>
/// A document of a claim file (accident report, registration, photo ...) with all its uploaded versions.
/// Rejected and archived documents are read-only.
/// </summary>
public class ClaimDocument : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    /// <summary>Stands for the category among the undecided items of a review.</summary>
    public const string UndecidedCategory = "category";

    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public DocumentCategory Category { get; private set; }

    /// <summary>True once a person chose the category; an automatic classification must not override it.</summary>
    public bool IsCategoryConfirmed { get; private set; }

    public DocumentStatus Status { get; private set; }
    public int CurrentVersionNumber { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? RejectedByUserId { get; private set; }
    public DateTime? RejectedAt { get; private set; }

    /// <summary>When a person last completed the document's review (every doubtful field decided).</summary>
    public DateTime? ReviewCompletedAt { get; private set; }

    public Guid? ReviewCompletedByUserId { get; private set; }

    private readonly List<DocumentVersion> _versions = [];
    public IReadOnlyCollection<DocumentVersion> Versions => _versions;

    protected ClaimDocument()
    {
    }

    internal ClaimDocument(Guid id, Guid tenantId, Guid claimFileId, DocumentCategory category) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ClaimFileId = Check.NotDefaultOrNull<Guid>(claimFileId, nameof(claimFileId));
        Category = category;
        IsCategoryConfirmed = category != DocumentCategory.Unknown;
        Status = DocumentStatus.Uploaded;
    }

    public DocumentVersion? CurrentVersion => _versions.FirstOrDefault(v => v.VersionNumber == CurrentVersionNumber);

    public bool IsEditable => Status is not DocumentStatus.Rejected and not DocumentStatus.Archived;

    /// <summary>Adds the uploaded file as the newest version and queues the document for processing.</summary>
    internal DocumentVersion AddVersion(Guid versionId, InspectedFile file, string storageKey, Guid? uploadedByUserId, DateTime now)
    {
        EnsureEditable();
        if (_versions.Any(v => v.Sha256 == file.Sha256))
        {
            throw new BusinessException(ExceptionCodes.Document.DuplicateVersion);
        }

        var version = new DocumentVersion(versionId, TenantId, Id, CurrentVersionNumber + 1, file, storageKey, uploadedByUserId, now);
        _versions.Add(version);
        CurrentVersionNumber = version.VersionNumber;
        Status = DocumentStatus.Queued;
        return version;
    }

    public void ChangeCategory(DocumentCategory category)
    {
        EnsureEditable();
        Category = category;
        IsCategoryConfirmed = true;
    }

    public void Reject(string? reason, Guid? userId, DateTime now)
    {
        EnsureEditable();
        RejectionReason = TextNormalizer.Optional(reason, nameof(reason), DocumentConstants.RejectionReasonMaxLength);
        RejectedByUserId = userId;
        RejectedAt = now;
        Status = DocumentStatus.Rejected;
    }

    /// <summary>
    /// A person has checked the document: it leaves review once its category is certain or chosen and every field the
    /// model was unsure of has a decision. Refused with the undecided field keys ("category" for the category) otherwise.
    /// </summary>
    /// <param name="analysis">The newest analysis of the current version.</param>
    public void CompleteReview(DocumentAnalysis? analysis, IReadOnlyCollection<FieldDecision> decisions, Guid? userId, DateTime now)
    {
        if (Status != DocumentStatus.NeedsReview)
        {
            throw new BusinessException(ExceptionCodes.Document.NotInReview);
        }

        var current = decisions.Where(d => d.DocumentVersionId == CurrentVersion?.Id);
        var undecided = ReviewedFields.Of(analysis, current).Where(f => f.NeedsReview).Select(f => f.Key).ToList();
        if (analysis?.CategoryNeedsReview == true && !IsCategoryConfirmed)
        {
            undecided.Insert(0, UndecidedCategory);
        }

        if (undecided.Count > 0)
        {
            throw new BusinessException(ExceptionCodes.Document.ReviewIncomplete)
                .WithData(ExceptionDataKeys.Fields, string.Join(", ", undecided));
        }

        Status = DocumentStatus.Processed;
        ReviewCompletedByUserId = userId;
        ReviewCompletedAt = now;
    }

    public void Archive()
    {
        Status = DocumentStatus.Archived;
    }

    /// <summary>Text extraction of <paramref name="versionId"/> started.</summary>
    public void MarkProcessing(Guid versionId) => SetProcessingStatus(versionId, DocumentStatus.Processing);

    /// <summary>Text extraction of <paramref name="versionId"/> failed and will be tried again.</summary>
    public void MarkProcessingRetry(Guid versionId) => SetProcessingStatus(versionId, DocumentStatus.Queued);

    public void MarkProcessed(Guid versionId, bool needsReview)
        => SetProcessingStatus(versionId, needsReview ? DocumentStatus.NeedsReview : DocumentStatus.Processed);

    public void MarkProcessingFailed(Guid versionId) => SetProcessingStatus(versionId, DocumentStatus.Failed);

    /// <summary>
    /// Sets an automatically predicted category. It stays unconfirmed, and it never replaces a person's choice.
    /// </summary>
    public void ApplyClassification(DocumentCategory category)
    {
        if (!IsCategoryConfirmed && IsEditable)
        {
            Category = category;
        }
    }

    public void QueueForReprocessing()
    {
        EnsureEditable();
        Status = DocumentStatus.Queued;
    }

    /// <summary>
    /// Processing reports on one version: a result for an older version, or for a rejected or archived document,
    /// leaves the document as it is.
    /// </summary>
    private void SetProcessingStatus(Guid versionId, DocumentStatus status)
    {
        if (IsEditable && CurrentVersion?.Id == versionId)
        {
            Status = status;
        }
    }

    private void EnsureEditable()
    {
        if (!IsEditable)
        {
            throw new BusinessException(ExceptionCodes.Document.NotEditable);
        }
    }
}
