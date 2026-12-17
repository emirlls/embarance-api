using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Findings;
using Volo.Abp.DependencyInjection;

namespace Embarance.Fakes;

/// <summary>Claims whose analysis input cannot be loaded (a broken record, a bug), to test giving up.</summary>
public class ClaimAnalysisFaults : ISingletonDependency
{
    public ConcurrentDictionary<Guid, bool> FailingClaims { get; } = new();
}

public class FaultyClaimAnalysisInputLoader : ClaimAnalysisInputLoader
{
    private readonly ClaimAnalysisFaults _faults;

    public FaultyClaimAnalysisInputLoader(IClaimDocumentRepository documentRepository, IDocumentAnalysisRepository analysisRepository,
        IFieldDecisionRepository decisionRepository, ClaimRequirementManager requirementManager, ClaimAnalysisFaults faults)
        : base(documentRepository, analysisRepository, decisionRepository, requirementManager)
    {
        _faults = faults;
    }

    public override Task<ClaimAnalysisInput> LoadAsync(ClaimFile claim, CancellationToken cancellationToken = default)
        => _faults.FailingClaims.ContainsKey(claim.Id)
            ? throw new InvalidOperationException("Broken claim.")
            : base.LoadAsync(claim, cancellationToken);
}
