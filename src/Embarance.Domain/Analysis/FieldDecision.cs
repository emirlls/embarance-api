using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Analysis;

/// <summary>What a person asks for one field of a document: confirm it, correct it to a value, or reject it with a reason.</summary>
public sealed record FieldDecisionRequest(string FieldKey, FieldDecisionKind Kind, string? Value, string? Note);

/// <summary>
/// A person's decision on one field of a document version. Decisions are only added, never changed: the model's value
/// stays as it was read and the newest decision is the value the claim uses (<see cref="ReviewedFields"/>). They belong
/// to the version, so reprocessing the same file keeps them and a new upload starts over.
/// </summary>
public class FieldDecision : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public Guid ClaimDocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public string FieldKey { get; private set; } = default!;
    public FieldType FieldType { get; private set; }
    public bool IsSensitive { get; private set; }
    public FieldDecisionKind Kind { get; private set; }

    /// <summary>The value decided on (confirmed or corrected); <c>null</c> for a rejection.</summary>
    public string? Value { get; private set; }

    public string? NormalizedValue { get; private set; }
    public string? Note { get; private set; }

    /// <summary>The model's field the decision was made on; <c>null</c> when a person added a value the model missed.</summary>
    public Guid? ExtractedFieldId { get; private set; }

    public Guid? DecidedByUserId { get; private set; }
    public DateTime DecidedAt { get; private set; }

    protected FieldDecision()
    {
    }

    private FieldDecision(Guid id, ClaimDocument document, Guid versionId, FieldDefinition definition, FieldDecisionKind kind,
        string? value, string? normalizedValue, string? note, Guid? extractedFieldId, Guid? userId, DateTime now) : base(id)
    {
        TenantId = document.TenantId;
        ClaimFileId = document.ClaimFileId;
        ClaimDocumentId = document.Id;
        DocumentVersionId = versionId;
        FieldKey = definition.Key;
        FieldType = definition.Type;
        IsSensitive = definition.IsSensitive;
        Kind = kind;
        Value = value;
        NormalizedValue = normalizedValue;
        Note = note;
        ExtractedFieldId = extractedFieldId;
        DecidedByUserId = userId;
        DecidedAt = now;
    }

    /// <param name="analysis">The newest analysis of the document's current version, if there is one.</param>
    /// <param name="previous">The decisions already made on the current version.</param>
    public static FieldDecision Create(Guid id, ClaimDocument document, DocumentAnalysis? analysis,
        IReadOnlyCollection<FieldDecision> previous, FieldDecisionRequest request, Guid? userId, DateTime now)
    {
        if (!document.IsEditable)
        {
            throw new BusinessException(ExceptionCodes.Document.NotEditable);
        }

        var version = document.CurrentVersion ?? throw new BusinessException(ExceptionCodes.Document.NotFound);
        if (analysis is not null && analysis.DocumentVersionId != version.Id)
        {
            throw new ArgumentException("The analysis is not of the document's current version.", nameof(analysis));
        }

        var current = ReviewedFields.Of(analysis, previous.Where(d => d.DocumentVersionId == version.Id))
            .FirstOrDefault(f => f.Key == request.FieldKey);
        var definition = (current is null ? null : new FieldDefinition(current.Key, current.Type, string.Empty, current.IsSensitive))
                         ?? DocumentFieldSchemas.Find(document.Category, request.FieldKey)
                         ?? throw new BusinessException(ExceptionCodes.FieldReview.UnknownField);
        var note = string.IsNullOrWhiteSpace(request.Note)
            ? null
            : Check.Length(request.Note.Trim(), nameof(request.Note), ReviewConstants.DecisionNoteMaxLength);

        var (value, normalized) = request.Kind switch
        {
            FieldDecisionKind.Confirmed when current is { IsRejected: false, NormalizedValue: not null } => (current.Value, current.NormalizedValue),
            FieldDecisionKind.Confirmed => throw new BusinessException(ExceptionCodes.FieldReview.NothingToConfirm),
            FieldDecisionKind.Corrected => Corrected(definition.Type, request.Value),
            FieldDecisionKind.Rejected when note is null => throw new BusinessException(ExceptionCodes.FieldReview.ReasonRequired),
            FieldDecisionKind.Rejected => ((string?)null, (string?)null),
            _ => throw new ArgumentOutOfRangeException(nameof(request), request.Kind, null)
        };

        return new FieldDecision(id, document, version.Id, definition, request.Kind, value, normalized, note,
            current?.ExtractedFieldId, userId, now);
    }

    private static (string?, string?) Corrected(FieldType type, string? value)
    {
        var trimmed = value?.Trim();
        var normalized = FieldValueNormalizer.Normalize(type, trimmed);
        if (normalized is null || trimmed!.Length > ProcessingConstants.FieldValueMaxLength
                               || normalized.Length > ProcessingConstants.FieldValueMaxLength)
        {
            throw new BusinessException(ExceptionCodes.FieldReview.InvalidValue);
        }

        return (trimmed, normalized);
    }
}
