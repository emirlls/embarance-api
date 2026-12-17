using System;
using System.Collections.Generic;
using Embarance.Enums;

namespace Embarance.Findings;

/// <summary>A finding as a rule produced it, before it is matched with the claim's stored findings.</summary>
/// <param name="Subject">What makes this finding this one (the differing values, the document): with the rule, field and
/// category it forms the fingerprint, so the same finding keeps its review decision across analyses.</param>
public sealed record FindingDraft(
    FindingKind Kind,
    string RuleCode,
    FindingSeverity Severity,
    double Confidence,
    string? FieldKey,
    DocumentCategory? Category,
    string Subject,
    IReadOnlyList<FindingEvidence> Evidence)
{
    public string Fingerprint => $"{RuleCode}|{FieldKey}|{Category}|{Subject}";
}

/// <summary>
/// Where a finding comes from. A document field has its document, version, field, page and quote; a value entered on
/// the claim record has no document.
/// </summary>
public sealed record FindingEvidence(
    Guid? ClaimDocumentId,
    Guid? DocumentVersionId,
    Guid? ExtractedFieldId,
    int? PageNumber,
    string? SourceText,
    string? Value,
    DocumentCategory? Category);
