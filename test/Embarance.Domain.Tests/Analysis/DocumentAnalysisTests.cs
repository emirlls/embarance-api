using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Embarance.Processing;
using Shouldly;
using Xunit;

namespace Embarance.Analysis;

public class DocumentAnalysisTests
{
    private const string AccidentText = "KAZA TESPİT TUTANAĞI\nKaza Tarihi: 14.11.2026\nAraç plakası: 34 ABC 123";

    private static (ClaimDocument Document, Guid VersionId) NewDocument(DocumentCategory category = DocumentCategory.Unknown)
    {
        var document = new ClaimDocument(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), category);
        var version = document.AddVersion(Guid.NewGuid(),
            new InspectedFile("t.pdf", DocumentFileType.Pdf, "application/pdf", 10, new string('a', DocumentConstants.Sha256Length)),
            "key", null, DateTime.UtcNow);
        return (document, version.Id);
    }

    private static List<DocumentPage> Pages(Guid documentId, Guid versionId, string text = AccidentText, double? ocr = null)
        => [new DocumentPage(Guid.NewGuid(), Guid.NewGuid(), documentId, versionId,
            new ExtractedPage(1, ocr is null ? PageExtractionMethod.TextLayer : PageExtractionMethod.Ocr, text, ocr, []))];

    private static AnalyzedField Field(string key, string value, string source, double confidence = 0.95, int page = 1)
        => new(key, value, page, source, confidence, ExtractionMethod.Rule, null);

    private static DocumentAnalysisResult Result(string category, double confidence, params AnalyzedField[] fields)
        => new(new AnalyzedClassification(category, confidence, ClassificationMethod.RuleAndModel), fields.ToList(), [], "qwen3:1.7b", "v1");

    private static DocumentAnalysis Analyze(ClaimDocument document, Guid versionId, DocumentAnalysisResult result, List<DocumentPage>? pages = null)
        => new(Guid.NewGuid(), document, versionId, result, pages ?? Pages(document.Id, versionId), Guid.NewGuid);

    [Fact]
    public void A_confident_result_with_grounded_valid_fields_needs_no_review()
    {
        var (document, versionId) = NewDocument();

        var analysis = Analyze(document, versionId, Result("AccidentReport", 0.9,
            Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123")));

        analysis.Category.ShouldBe(DocumentCategory.AccidentReport);
        analysis.CategoryNeedsReview.ShouldBeFalse();
        analysis.NeedsReview.ShouldBeFalse();
        var date = analysis.Fields.Single(f => f.Key == FieldKeys.IncidentDate);
        (date.Type, date.NormalizedValue, date.PageNumber, date.ReviewReason).ShouldBe((FieldType.Date, "2026-11-14", 1, FieldReviewReason.None));
        analysis.Fields.Single(f => f.Key == FieldKeys.PlateNumber).NormalizedValue.ShouldBe("34ABC123");
        (analysis.ModelName, analysis.PromptVersion).ShouldBe(("qwen3:1.7b", "v1"));
    }

    [Theory]
    [InlineData("AccidentReport", 0.5)]
    [InlineData("Unknown", 0.0)]
    [InlineData("NotACategory", 0.9)]
    public void An_uncertain_category_needs_review(string category, double confidence)
    {
        var (document, versionId) = NewDocument();

        var analysis = Analyze(document, versionId, Result(category, confidence));

        analysis.CategoryNeedsReview.ShouldBeTrue();
        analysis.NeedsReview.ShouldBeTrue();
    }

    [Fact]
    public void A_category_a_person_confirmed_is_kept()
    {
        var (document, versionId) = NewDocument(DocumentCategory.AccidentReport);

        var analysis = Analyze(document, versionId, Result("Invoice", 0.9));

        (analysis.Category, analysis.ClassificationMethod, analysis.CategoryNeedsReview)
            .ShouldBe((DocumentCategory.AccidentReport, ClassificationMethod.Confirmed, false));
    }

    [Fact]
    public void Each_field_explains_why_it_needs_review()
    {
        var (document, versionId) = NewDocument();

        var analysis = Analyze(document, versionId, Result("AccidentReport", 0.9,
            Field(FieldKeys.IncidentDate, "31.02.2026", "Düzenleme: 31.02.2026"),
            Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123", confidence: 0.6),
            Field(FieldKeys.IncidentLocation, "Ankara", "Kaza Ankara'da oldu")),
            Pages(document.Id, versionId, AccidentText + "\nDüzenleme: 31.02.2026"));

        var reasons = analysis.Fields.ToDictionary(f => f.Key, f => f.ReviewReason);
        reasons[FieldKeys.IncidentDate].ShouldBe(FieldReviewReason.InvalidValue);
        reasons[FieldKeys.PlateNumber].ShouldBe(FieldReviewReason.LowConfidence);
        reasons[FieldKeys.IncidentLocation].ShouldBe(FieldReviewReason.SourceNotFound);
        analysis.Fields.ShouldAllBe(f => f.NeedsReview);
        analysis.Fields.Single(f => f.Key == FieldKeys.IncidentDate).NormalizedValue.ShouldBeNull();
        analysis.NeedsReview.ShouldBeTrue();
    }

    [Fact]
    public void Fields_outside_the_categorys_schema_or_on_missing_pages_are_not_kept()
    {
        var (document, versionId) = NewDocument();

        var analysis = Analyze(document, versionId, Result("AccidentReport", 0.9,
            Field(FieldKeys.InvoiceAmount, "100", "Kaza Tarihi"),
            Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123", page: 7),
            Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            Field(FieldKeys.IncidentDate, "15.11.2026", "Kaza Tarihi: 14.11.2026")));

        analysis.Fields.Select(f => f.Key).ShouldBe([FieldKeys.IncidentDate]);
        analysis.Fields.Single().Value.ShouldBe("14.11.2026");
    }

    [Fact]
    public void Low_ocr_quality_or_an_empty_document_needs_review()
    {
        var (document, versionId) = NewDocument();

        Analyze(document, versionId, Result("AccidentReport", 0.9), Pages(document.Id, versionId, ocr: 0.4))
            .NeedsReview.ShouldBeTrue();
        Analyze(document, versionId, Result("AccidentReport", 0.9), Pages(document.Id, versionId, text: " "))
            .NeedsReview.ShouldBeTrue();
    }

    [Fact]
    public void A_sensitive_field_is_marked()
    {
        var (document, versionId) = NewDocument();

        var analysis = Analyze(document, versionId, Result("IdentityDocument", 0.9,
            Field(FieldKeys.NationalIdNumber, "10000000146", "T.C. Kimlik No: 10000000146")),
            Pages(document.Id, versionId, "KİMLİK KARTI T.C. Kimlik No: 10000000146"));

        analysis.Fields.Single().IsSensitive.ShouldBeTrue();
    }

    [Fact]
    public void A_confident_prediction_sets_the_category_without_confirming_it_and_never_overrides_a_person()
    {
        var (document, _) = NewDocument();
        document.ApplyClassification(DocumentCategory.Invoice);
        (document.Category, document.IsCategoryConfirmed).ShouldBe((DocumentCategory.Invoice, false));

        document.ChangeCategory(DocumentCategory.ExpertReport);
        document.ApplyClassification(DocumentCategory.Invoice);
        (document.Category, document.IsCategoryConfirmed).ShouldBe((DocumentCategory.ExpertReport, true));
    }
}
