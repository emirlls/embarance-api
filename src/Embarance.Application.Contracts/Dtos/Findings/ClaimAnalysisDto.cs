using System;
using System.Collections.Generic;
using Embarance.Enums;

namespace Embarance.Dtos.Findings;

/// <summary>
/// The claim's analysis (spec §4.9). It describes what the documents state; it never decides acceptance, fault, payment
/// or a legal outcome. A statement without sources is "belgelerde doğrulanamadı".
/// </summary>
public class ClaimAnalysisDto
{
    public Guid ClaimFileId { get; set; }

    /// <summary><c>null</c> when the claim was never analyzed.</summary>
    public ClaimAnalysisStatus? Status { get; set; }

    public DateTime? RequestedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? LastErrorCode { get; set; }

    public List<SummaryStatementDto> IncidentSummary { get; set; } = [];
    public string? SummaryModel { get; set; }
    public string? SummaryPromptVersion { get; set; }
    public string? SummaryWarning { get; set; }

    public List<SummaryDocumentDto> Documents { get; set; } = [];
    public List<KeyFactDto> KeyFacts { get; set; } = [];
    public List<ClaimFindingDto> MissingItems { get; set; } = [];
    public List<ClaimFindingDto> Inconsistencies { get; set; } = [];
    public List<ReviewPointDto> ReviewPoints { get; set; } = [];
    public List<ChecklistItemDto> Checklist { get; set; } = [];
}

public class SummaryStatementDto
{
    public string Text { get; set; } = default!;
    public bool IsVerified => Sources.Count > 0;
    public List<EvidenceDto> Sources { get; set; } = [];
}

public class SummaryDocumentDto
{
    public Guid Id { get; set; }
    public string? FileName { get; set; }
    public DocumentCategory Category { get; set; }
    public DocumentStatus Status { get; set; }
}

/// <summary>A value the documents agree on.</summary>
public class KeyFactDto
{
    public string Key { get; set; } = default!;
    public string Value { get; set; } = default!;
    public string NormalizedValue { get; set; } = default!;
    public List<EvidenceDto> Sources { get; set; } = [];
}

/// <summary>An open finding or a document in review.</summary>
public class ReviewPointDto
{
    public Guid? FindingId { get; set; }
    public Guid? ClaimDocumentId { get; set; }
    public string Reason { get; set; } = default!;
    public FindingSeverity? Severity { get; set; }
}

public class ChecklistItemDto
{
    public DocumentCategory Category { get; set; }
    public bool IsPresent { get; set; }
    public List<ChecklistFieldDto> Fields { get; set; } = [];
}

public class ChecklistFieldDto
{
    public string Key { get; set; } = default!;
    public bool IsPresent { get; set; }
}
