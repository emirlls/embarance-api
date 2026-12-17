using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Embarance.Processing;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Analysis;

/// <summary>
/// One analysis run of a document version: its category and extracted fields. The processing service's answer is
/// untrusted, so it is checked here: unknown fields and pages are dropped, values are normalized, and each source quote
/// must be on its page. Runs are kept (the newest is current), with the model and prompt that produced them.
/// </summary>
public class DocumentAnalysis : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimDocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public DocumentCategory Category { get; private set; }
    public double CategoryConfidence { get; private set; }
    public ClassificationMethod ClassificationMethod { get; private set; }
    public bool CategoryNeedsReview { get; private set; }
    public bool NeedsReview { get; private set; }

    /// <summary>The page text is missing or its OCR quality is too low to rely on.</summary>
    public bool HasPoorText { get; private set; }
    public string ModelName { get; private set; } = default!;
    public string PromptVersion { get; private set; } = default!;

    private readonly List<ExtractedField> _fields = [];
    public IReadOnlyCollection<ExtractedField> Fields => _fields;

    protected DocumentAnalysis()
    {
    }

    /// <param name="confirmedCategory">The category a person had confirmed when the job started, which the
    /// processing service was told to use; a later confirmation is applied by the next run, not mixed into this one.</param>
    internal DocumentAnalysis(Guid id, ClaimDocument document, Guid documentVersionId, DocumentAnalysisResult result,
        IReadOnlyList<DocumentPage> pages, DocumentCategory? confirmedCategory, Func<Guid> newId) : base(id)
    {
        TenantId = document.TenantId;
        ClaimDocumentId = document.Id;
        DocumentVersionId = documentVersionId;
        ModelName = Truncate(result.ModelName, ProcessingConstants.ModelNameMaxLength);
        PromptVersion = Truncate(result.PromptVersion, ProcessingConstants.PromptVersionMaxLength);

        if (confirmedCategory is { } confirmed)
        {
            (Category, CategoryConfidence, ClassificationMethod) = (confirmed, 1, ClassificationMethod.Confirmed);
        }
        else
        {
            // By name only: "8" or "Invoice,Other" would also parse.
            Category = Enum.GetNames<DocumentCategory>().Contains(result.Classification.Category)
                ? Enum.Parse<DocumentCategory>(result.Classification.Category)
                : DocumentCategory.Unknown;
            CategoryConfidence = Math.Clamp(result.Classification.Confidence, 0, 1);
            ClassificationMethod = result.Classification.Method;
            CategoryNeedsReview = Category == DocumentCategory.Unknown
                                  || CategoryConfidence < ProcessingConstants.AutoClassificationThreshold;
        }

        var pageTexts = pages.ToDictionary(p => p.PageNumber, p => p.Text);
        foreach (var field in result.Fields.DistinctBy(f => f.Key))
        {
            var definition = DocumentFieldSchemas.Find(Category, field.Key);
            if (definition is null || !pageTexts.TryGetValue(field.PageNumber, out var pageText))
            {
                continue;
            }

            // The quote must be on the page and hold the value: a real quote of other words proves nothing.
            var sourceFound = TextFold.Contains(pageText, field.SourceText) && TextFold.Contains(field.SourceText, field.Value);
            _fields.Add(new ExtractedField(newId(), TenantId, Id, definition, field, sourceFound));
        }

        HasPoorText = pages.All(p => !TextFold.HasText(p.Text))
                      || pages.Any(p => p.OcrConfidence < ProcessingConstants.LowOcrConfidence);
        var partial = result.Warnings.Contains(ProcessingConstants.Warnings.TextTruncatedForModel)
                      || result.Warnings.Contains(ProcessingConstants.Warnings.ModelAnswerInvalid);
        NeedsReview = CategoryNeedsReview || HasPoorText || partial || _fields.Any(f => f.NeedsReview);
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
