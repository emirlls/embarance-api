using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Findings;
using Volo.Abp.DependencyInjection;

namespace Embarance.Findings;

/// <summary>Gathers what the claim rules and the summary look at: documents, their newest analyses, the checklist.</summary>
public class ClaimAnalysisInputLoader : ITransientDependency
{
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly IDocumentAnalysisRepository _analysisRepository;
    private readonly ClaimRequirementManager _requirementManager;

    public ClaimAnalysisInputLoader(IClaimDocumentRepository documentRepository, IDocumentAnalysisRepository analysisRepository,
        ClaimRequirementManager requirementManager)
    {
        _documentRepository = documentRepository;
        _analysisRepository = analysisRepository;
        _requirementManager = requirementManager;
    }

    public virtual async Task<ClaimAnalysisInput> LoadAsync(ClaimFile claim, CancellationToken cancellationToken = default)
    {
        var documents = await _documentRepository.GetListByClaimAsync(claim.Id, cancellationToken);
        var versionIds = documents.Where(d => d.CurrentVersion is not null).Select(d => d.CurrentVersion!.Id).ToList();
        var analyses = (await _analysisRepository.GetLatestByVersionsAsync(versionIds, cancellationToken))
            .ToDictionary(a => a.DocumentVersionId);
        var (requirements, _) = await _requirementManager.GetAsync(claim.TenantId!.Value, cancellationToken);

        var states = documents
            .OrderBy(d => d.CreationTime)
            .Select(d => new DocumentState(d, d.CurrentVersion is null ? null : analyses.GetValueOrDefault(d.CurrentVersion.Id)))
            .ToList();
        return new ClaimAnalysisInput(claim, states, requirements);
    }
}
