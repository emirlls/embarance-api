using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Documents;
using Embarance.Dtos.Analysis;
using Embarance.Dtos.Reviews;
using Embarance.Reviews;

namespace Embarance.Mappings;

public static class ReviewMappings
{
    public static DocumentReviewDto ToReviewDto(this ClaimDocument document, DocumentAnalysis? analysis,
        IReadOnlyCollection<FieldDecision> decisions, bool canViewSensitiveData)
    {
        var read = analysis?.Fields.ToDictionary(f => f.Id) ?? [];
        return new DocumentReviewDto
        {
            ClaimDocumentId = document.Id,
            VersionNumber = document.CurrentVersionNumber,
            Status = document.Status,
            Category = document.Category,
            IsCategoryConfirmed = document.IsCategoryConfirmed,
            CategoryNeedsReview = analysis?.CategoryNeedsReview == true && !document.IsCategoryConfirmed,
            ReviewCompletedAt = document.ReviewCompletedAt,
            ReviewCompletedByUserId = document.ReviewCompletedByUserId,
            Fields = ReviewedFields.Of(analysis, decisions)
                .OrderBy(f => f.PageNumber ?? int.MaxValue).ThenBy(f => f.Key)
                .Select(f => f.ToDto(f.ExtractedFieldId is { } id ? read[id] : null,
                    decisions.Where(d => d.FieldKey == f.Key), canViewSensitiveData))
                .ToList()
        };
    }

    private static ReviewedFieldDto ToDto(this ReviewedField field, ExtractedField? read, IEnumerable<FieldDecision> decisions,
        bool canViewSensitiveData)
    {
        var masked = field.IsSensitive && !canViewSensitiveData;
        return new ReviewedFieldDto
        {
            Key = field.Key,
            Type = field.Type,
            Value = Shown(field.Value, masked, canViewSensitiveData),
            NormalizedValue = Shown(field.NormalizedValue, masked, canViewSensitiveData),
            Confidence = field.Confidence,
            ExtractedFieldId = field.ExtractedFieldId,
            ModelValue = Shown(read?.Value, masked, canViewSensitiveData),
            ModelNormalizedValue = Shown(read?.NormalizedValue, masked, canViewSensitiveData),
            PageNumber = field.PageNumber,
            // The quote of a sensitive field is the value itself.
            SourceText = masked ? null : Shown(field.SourceText, false, canViewSensitiveData),
            BoundingBox = read?.BoundingBox is { } box
                ? new FieldBoxDto { X = box.X, Y = box.Y, Width = box.Width, Height = box.Height }
                : null,
            IsSensitive = field.IsSensitive,
            IsMasked = masked,
            NeedsReview = field.NeedsReview,
            ReviewReason = field.ReviewReason,
            Decision = field.Decision?.Kind,
            Decisions = decisions.OrderBy(d => d.DecidedAt).Select(d => new FieldDecisionDto
            {
                Id = d.Id,
                Kind = d.Kind,
                Value = Shown(d.Value, masked, canViewSensitiveData),
                NormalizedValue = Shown(d.NormalizedValue, masked, canViewSensitiveData),
                Note = Shown(d.Note, false, canViewSensitiveData),
                DecidedByUserId = d.DecidedByUserId,
                DecidedAt = d.DecidedAt
            }).ToList()
        };
    }

    public static ClaimNoteDto ToDto(this ClaimNote note, bool canViewSensitiveData) => new()
    {
        Id = note.Id,
        ClaimFileId = note.ClaimFileId,
        Text = Shown(note.Text, false, canViewSensitiveData)!,
        CreatorId = note.CreatorId,
        CreationTime = note.CreationTime
    };

    public static ClaimTaskDto ToDto(this ClaimTask task, string claimNumber, DateTime now) => new()
    {
        Id = task.Id,
        ClaimFileId = task.ClaimFileId,
        ClaimNumber = claimNumber,
        Title = task.Title,
        Description = task.Description,
        AssignedUserId = task.AssignedUserId,
        DueAt = task.DueAt,
        Status = task.Status,
        IsOverdue = task.IsOverdue(now),
        ClosedByUserId = task.ClosedByUserId,
        ClosedAt = task.ClosedAt,
        CreatorId = task.CreatorId,
        CreationTime = task.CreationTime
    };

    /// <summary>
    /// A sensitive value is masked whole (all but its last four characters); any other text only where it holds a
    /// kimlik no.
    /// </summary>
    public static string? Shown(string? value, bool masked, bool canViewSensitiveData)
        => value is null ? null
            : masked ? SensitiveText.Mask(new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray()))
            : canViewSensitiveData ? value
            : SensitiveText.MaskNationalIds(value);
}
