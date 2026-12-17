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
    public string ModelName { get; private set; } = default!;
    public string PromptVersion { get; private set; } = default!;

    private readonly List<ExtractedField> _fields = [];
    public IReadOnlyCollection<ExtractedField> Fields => _fields;

    protected DocumentAnalysis()
    {
    }

    internal DocumentAnalysis(Guid id, ClaimDocument document, Guid documentVersionId, DocumentAnalysisResult result,
        IReadOnlyList<DocumentPage> pages, Func<Guid> newId) : base(id)
    {
        TenantId = document.TenantId;
        ClaimDocumentId = document.Id;
        DocumentVersionId = documentVersionId;
        ModelName = Truncate(result.ModelName, ProcessingConstants.ModelNameMaxLength);
        PromptVersion = Truncate(result.PromptVersion, ProcessingConstants.PromptVersionMaxLength);

        if (document.IsCategoryConfirmed)
        {
            (Category, CategoryConfidence, ClassificationMethod) = (document.Category, 1, ClassificationMethod.Confirmed);
        }
        else
        {
            Category = Enum.TryParse<DocumentCategory>(result.Classification.Category, out var category)
                       && Enum.IsDefined(category) ? category : DocumentCategory.Unknown;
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

            var sourceFound = TextFold.Contains(pageText, field.SourceText) && TextFold.Contains(pageText, field.Value);
            _fields.Add(new ExtractedField(newId(), TenantId, Id, definition, field, sourceFound));
        }

        var poorText = pages.All(p => !TextFold.HasText(p.Text))
                       || pages.Any(p => p.OcrConfidence < ProcessingConstants.LowOcrConfidence);
        NeedsReview = CategoryNeedsReview || poorText || _fields.Any(f => f.NeedsReview);
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
