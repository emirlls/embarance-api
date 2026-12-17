using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Shouldly;
using Xunit;

namespace Embarance.Processing;

/// <summary>Calls to the processing service from background work carry a correlation id that ties a chain together.</summary>
public class ProcessingCorrelationTests : EmbaranceApplicationTestBase
{
    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private FakeClaimSummarizer Summarizer => GetRequiredService<FakeClaimSummarizer>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public ProcessingCorrelationTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        Summarizer.Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    [Fact]
    public async Task Both_stages_of_a_document_version_share_one_correlation_id_and_other_versions_get_their_own()
    {
        var claim = await CreateClaimAsync();
        await UploadAsync(claim.Id, [.. PdfContent, 1]);
        await UploadAsync(claim.Id, [.. PdfContent, 2]);
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9));

        while (await GetRequiredService<DocumentProcessingJobRunner>().RunDueJobsAsync() > 0)
        {
        }

        var extraction = Extractor.CorrelationIds.ToList();
        var analysis = Analyzer.CorrelationIds.ToList();
        extraction.Count.ShouldBe(2);
        extraction.ShouldAllBe(id => !string.IsNullOrEmpty(id));
        extraction.Distinct().Count().ShouldBe(2);
        analysis.OrderBy(id => id).ShouldBe(extraction.OrderBy(id => id));
    }

    [Fact]
    public async Task A_claim_analysis_calls_the_summarizer_under_a_correlation_id()
    {
        var claim = await CreateClaimAsync();
        await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 128"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128")));
        while (await GetRequiredService<DocumentProcessingJobRunner>().RunDueJobsAsync() > 0)
        {
        }

        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);
        while (await GetRequiredService<ClaimAnalysisRunner>().RunDueAsync() > 0)
        {
        }

        Summarizer.CorrelationIds.ShouldNotBeEmpty();
        Summarizer.CorrelationIds.ShouldAllBe(id => !string.IsNullOrEmpty(id));
    }
}
