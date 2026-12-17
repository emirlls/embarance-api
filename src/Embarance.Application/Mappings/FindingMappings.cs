using System.Collections.Generic;
using System.Linq;
using Embarance.Claims;
using Embarance.Dtos.Findings;
using Embarance.Findings;

namespace Embarance.Mappings;

public static class FindingMappings
{
    public static ClaimFindingDto ToDto(this ClaimFinding finding, bool canViewSensitiveData) => new()
    {
        Id = finding.Id,
        ClaimFileId = finding.ClaimFileId,
        Kind = finding.Kind,
        RuleCode = finding.RuleCode,
        FieldKey = finding.FieldKey,
        Category = finding.Category,
        Severity = finding.Severity,
        Confidence = finding.Confidence,
        Evidence = finding.Evidence.ToDtos(canViewSensitiveData),
        IsActive = finding.IsActive,
        DetectedAt = finding.DetectedAt,
        RetiredAt = finding.RetiredAt,
        ReviewStatus = finding.ReviewStatus,
        ReviewNote = Visible(finding.ReviewNote, canViewSensitiveData),
        ReviewedByUserId = finding.ReviewedByUserId,
        ReviewedAt = finding.ReviewedAt,
        ReviewHistory = finding.ReviewHistory
            .Select(r => new FindingReviewEntryDto
            {
                Status = r.Status, Note = Visible(r.Note, canViewSensitiveData), UserId = r.UserId, At = r.At
            })
            .ToList()
    };

    /// <summary>Quotes are page text: a kimlik no in them is masked like in the page itself.</summary>
    public static List<EvidenceDto> ToDtos(this IEnumerable<FindingEvidence> evidence, bool canViewSensitiveData)
        => evidence.Select(e => new EvidenceDto
        {
            ClaimDocumentId = e.ClaimDocumentId,
            DocumentVersionId = e.DocumentVersionId,
            ExtractedFieldId = e.ExtractedFieldId,
            Category = e.Category,
            PageNumber = e.PageNumber,
            SourceText = Visible(e.SourceText, canViewSensitiveData),
            Value = Visible(e.Value, canViewSensitiveData)
        }).ToList();

    public static ReviewQueueItemDto ToDto(this ReviewQueueItem item) => new()
    {
        ClaimFileId = item.ClaimFileId,
        ClaimNumber = item.ClaimNumber,
        Status = item.Status,
        Priority = item.Priority,
        SlaDueAt = item.SlaDueAt,
        AssignedUserId = item.AssignedUserId,
        OpenFindingCount = item.OpenFindingCount,
        HighestSeverity = item.HighestSeverity,
        DocumentsInReview = item.DocumentsInReview
    };

    private static string? Visible(string? value, bool canViewSensitiveData)
        => value is null || canViewSensitiveData ? value : SensitiveText.MaskNationalIds(value);
}
