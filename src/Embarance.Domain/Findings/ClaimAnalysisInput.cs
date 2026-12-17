using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Documents;

using Embarance.Enums;

namespace Embarance.Findings;

/// <summary>What the claim rules look at: the claim record, its documents with their newest analysis, and the checklist.</summary>
public sealed record ClaimAnalysisInput(ClaimFile Claim, IReadOnlyList<DocumentState> Documents, ClaimRequirementSet Requirements)
{
    /// <summary>Documents that count as evidence: not rejected or archived.</summary>
    public IEnumerable<DocumentState> Active => Documents.Where(d => d.Document.IsEditable && d.Document.CurrentVersion is not null);

    /// <summary>Valid (normalized) field values of the active documents, as people decided them.</summary>
    public IEnumerable<(DocumentState State, ReviewedField Field)> ValidFields
        => Active.SelectMany(d => d.Fields.Usable().Select(f => (d, f)));
}

/// <param name="Analysis">The newest analysis of the current version; <c>null</c> while it is processing or when it failed.</param>
/// <param name="Decisions">People's decisions on the fields of the current version.</param>
public sealed record DocumentState(ClaimDocument Document, DocumentAnalysis? Analysis, IReadOnlyList<FieldDecision> Decisions)
{
    public DocumentState(ClaimDocument document, DocumentAnalysis? analysis) : this(document, analysis, [])
    {
    }

    /// <summary>The fields the claim uses: the model's, corrected or confirmed by people; rejected ones left out.</summary>
    public IReadOnlyList<ReviewedField> Fields => ReviewedFields.Of(Analysis, Decisions).Where(f => !f.IsRejected).ToList();

    /// <summary>It could not be processed, or its text is missing or too poor to rely on. A damage photo has no text to read.</summary>
    public bool IsUnreadable => Document.Status == DocumentStatus.Failed
                                || (Analysis?.HasPoorText == true && Document.Category != DocumentCategory.DamagePhoto);
}
