using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Embarance.Findings;

/// <param name="Sentences">Untrusted: <see cref="ClaimNarrative.Validate"/> decides what is kept.</param>
public sealed record ClaimSummaryResult(IReadOnlyList<SummarySentence> Sentences, string ModelName, string PromptVersion);

/// <summary>Writes the short incident summary from the claim's facts (the processing service's local model).</summary>
public interface IClaimSummarizer
{
    /// <exception cref="Processing.DocumentProcessingException">The service failed or gave an unusable answer.</exception>
    Task<ClaimSummaryResult> SummarizeAsync(IReadOnlyList<ClaimFact> facts, CancellationToken cancellationToken);
}
