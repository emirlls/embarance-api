using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Enums;
using Embarance.Etos;
using Embarance.Mappings;
using Embarance.Observability;
using Embarance.Processing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace Embarance.Findings;

/// <summary>
/// Runs due claim analyses of every tenant, in three steps: start it and store its findings (one transaction, so the
/// findings show at once), ask for the summary (no transaction is held during the slow call), then store the summary
/// (one transaction). Document content is never logged.
/// </summary>
public class ClaimAnalysisRunner : ITransientDependency
{
    public const string NoModel = "none";

    public static class Warnings
    {
        public const string NoFacts = "NoFacts";
        public const string NoSupportedSentence = "NoSupportedSentence";
    }

    private const int BatchSize = 10;
    private const int CompletionAttempts = 3;

    private readonly IClaimAnalysisRepository _analysisRepository;
    private readonly IClaimFindingRepository _findingRepository;
    private readonly IClaimFileRepository _claimRepository;
    private readonly ClaimAnalysisInputLoader _inputLoader;
    private readonly ClaimFindingReconciler _reconciler;
    private readonly IClaimSummarizer _summarizer;
    private readonly IDistributedEventBus _eventBus;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly PipelineMetrics _metrics;
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public ILogger<ClaimAnalysisRunner> Logger { get; set; } = NullLogger<ClaimAnalysisRunner>.Instance;

    public ClaimAnalysisRunner(
        IClaimAnalysisRepository analysisRepository,
        IClaimFindingRepository findingRepository,
        IClaimFileRepository claimRepository,
        ClaimAnalysisInputLoader inputLoader,
        ClaimFindingReconciler reconciler,
        IClaimSummarizer summarizer,
        IDistributedEventBus eventBus,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        IDataFilter dataFilter,
        IGuidGenerator guidGenerator,
        IClock clock,
        PipelineMetrics metrics,
        ICorrelationIdProvider correlationIdProvider)
    {
        _analysisRepository = analysisRepository;
        _findingRepository = findingRepository;
        _claimRepository = claimRepository;
        _inputLoader = inputLoader;
        _reconciler = reconciler;
        _summarizer = summarizer;
        _eventBus = eventBus;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _metrics = metrics;
        _correlationIdProvider = correlationIdProvider;
    }

    /// <returns>The number of analyses that were attempted.</returns>
    public async Task<int> RunDueAsync(CancellationToken cancellationToken = default)
    {
        var attempted = 0;
        foreach (var (id, tenantId) in await GetDueAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (_currentTenant.Change(tenantId))
            {
                if (await RunAsync(id, cancellationToken))
                {
                    attempted++;
                }
            }
        }

        return attempted;
    }

    private async Task<List<(Guid Id, Guid? TenantId)>> GetDueAsync(CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var due = await _analysisRepository.GetDueAsync(_clock.Now, BatchSize, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return due.Select(a => (a.Id, a.TenantId)).ToList();
        }
    }

    private async Task<bool> RunAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await StartAsync(id, cancellationToken) is not { } run)
        {
            return false;
        }

        // One run of the analysis, summary call included, under the run's id.
        var correlationId = run.ToString("N");
        using var correlation = _correlationIdProvider.Change(correlationId);
        using var scope = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId, ["TenantId"] = _currentTenant.Id, ["ClaimAnalysisId"] = id
        });
        var stopwatch = Stopwatch.StartNew();
        List<ClaimFact>? facts;
        try
        {
            facts = await StoreFindingsAsync(id, run, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The attempt is already counted (started in its own transaction): it is retried, then failed for good.
            Logger.LogError(exception, "Claim analysis {AnalysisId} failed.", id);
            await FailAsync(id, run, cancellationToken);
            _metrics.ClaimAnalysisRan(stopwatch.Elapsed, completed: false);
            return true;
        }

        if (facts is null)
        {
            return true;
        }

        var (statements, model, promptVersion, warning) = await SummarizeAsync(id, facts, cancellationToken);
        await CompleteAsync(id, run, statements, model, promptVersion, warning, cancellationToken);
        _metrics.ClaimAnalysisRan(stopwatch.Elapsed, completed: true);
        return true;
    }

    /// <returns>
    /// The run's id, which identifies it while its lease holds; <c>null</c> when there is nothing to run (not due,
    /// or taken by another worker).
    /// </returns>
    private async Task<Guid?> StartAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var analysis = await _analysisRepository.GetAsync(id, cancellationToken: cancellationToken);
            var started = analysis.Start(_clock.Now);
            await _analysisRepository.UpdateAsync(analysis, cancellationToken: cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return started ? analysis.RunId : null;
        }
        catch (AbpDbConcurrencyException)
        {
            // The claim changed (a new request) or another worker took it at the same moment: it runs again later.
            return null;
        }
    }

    /// <summary>Evaluates the rules and stores the findings (one transaction, so they show at once).</summary>
    /// <returns>The facts for the summary; <c>null</c> when another worker took the analysis over (this run's lease expired).</returns>
    private async Task<List<ClaimFact>?> StoreFindingsAsync(Guid id, Guid run, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var analysis = await _analysisRepository.GetAsync(id, cancellationToken: cancellationToken);
        if (!analysis.IsCurrentRun(run))
        {
            return null;
        }

        var facts = await StoreFindingsAsync(analysis, _clock.Now, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        return facts;
    }

    private async Task<List<ClaimFact>> StoreFindingsAsync(ClaimAnalysis analysis, DateTime now, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.FindAsync(analysis.ClaimFileId, includeDetails: false, cancellationToken);
        var existing = await _findingRepository.GetByClaimAsync(analysis.ClaimFileId, includeRetired: true, cancellationToken);
        if (claim is null)
        {
            // The claim was deleted: nothing of it needs a look any more.
            existing.ForEach(f => f.Retire(now));
            await _findingRepository.UpdateManyAsync(existing, cancellationToken: cancellationToken);
            return [];
        }

        var input = await _inputLoader.LoadAsync(claim, cancellationToken);
        var drafts = ClaimRules.All.SelectMany(rule => rule.Evaluate(input));
        var findings = _reconciler.Reconcile(analysis.TenantId!.Value, claim.Id, existing, drafts, _guidGenerator.Create, now);

        var stored = existing.Select(f => f.Id).ToHashSet();
        await _findingRepository.UpdateManyAsync(existing, cancellationToken: cancellationToken);
        await _findingRepository.InsertManyAsync(findings.Where(f => !stored.Contains(f.Id)), cancellationToken: cancellationToken);
        return ClaimFacts.From(input);
    }

    private async Task<(List<SummaryStatement> Statements, string Model, string PromptVersion, string? Warning)> SummarizeAsync(
        Guid id, List<ClaimFact> documentFacts, CancellationToken cancellationToken)
    {
        // A kimlik no in a free-text fact never leaves for the model, and so never reaches a stored sentence.
        var facts = documentFacts
            .Select(f => f with
            {
                Value = SensitiveText.MaskNationalIds(f.Value), NormalizedValue = SensitiveText.MaskNationalIds(f.NormalizedValue)
            })
            .ToList();
        if (facts.Count == 0)
        {
            return (ClaimNarrative.ToStatements(ClaimNarrative.Fallback(facts), facts), NoModel, NoModel, Warnings.NoFacts);
        }

        try
        {
            var result = await _summarizer.SummarizeAsync(facts, cancellationToken);
            var sentences = ClaimNarrative.Validate(result.Sentences, facts);
            return sentences.Count > 0
                ? (ClaimNarrative.ToStatements(sentences, facts), result.ModelName, result.PromptVersion, null)
                : (ClaimNarrative.ToStatements(ClaimNarrative.Fallback(facts), facts), result.ModelName, result.PromptVersion,
                    Warnings.NoSupportedSentence);
        }
        catch (DocumentProcessingException exception)
        {
            Logger.LogWarning("Summary of claim analysis {AnalysisId} failed: {ErrorCode}", id, exception.ErrorCode);
            return (ClaimNarrative.ToStatements(ClaimNarrative.Fallback(facts), facts), NoModel, NoModel, exception.ErrorCode);
        }
    }

    private async Task CompleteAsync(Guid id, Guid run, List<SummaryStatement> statements, string model, string promptVersion, string? warning,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                var analysis = await _analysisRepository.GetAsync(id, cancellationToken: cancellationToken);
                if (!analysis.IsCurrentRun(run))
                {
                    // Another worker took it over (this run outlived its lease): its result is the one that counts.
                    return;
                }

                analysis.Complete(statements, model, promptVersion, warning, _clock.Now);
                await _analysisRepository.UpdateAsync(analysis, cancellationToken: cancellationToken);
                await PublishAnalyzedAsync(analysis, cancellationToken);
                await unitOfWork.CompleteAsync(cancellationToken);
                return;
            }
            catch (AbpDbConcurrencyException) when (attempt < CompletionAttempts)
            {
                // A request came in while it ran: complete it again on the fresh row (it then stays due).
            }
        }
    }

    private async Task PublishAnalyzedAsync(ClaimAnalysis analysis, CancellationToken cancellationToken)
    {
        var open = (await _findingRepository.GetByClaimAsync(analysis.ClaimFileId, includeRetired: false, cancellationToken))
            .Where(f => f.ReviewStatus == FindingReviewStatus.Open)
            .ToList();
        await _eventBus.PublishAsync(new ClaimAnalyzedEto
        {
            TenantId = analysis.TenantId!.Value,
            ClaimFileId = analysis.ClaimFileId,
            OpenFindingCount = open.Count,
            MissingCount = open.Count(f => f.Kind != FindingKind.Inconsistency),
            InconsistencyCount = open.Count(f => f.Kind == FindingKind.Inconsistency)
        });
    }

    private async Task FailAsync(Guid id, Guid run, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var analysis = await _analysisRepository.GetAsync(id, cancellationToken: cancellationToken);
        if (analysis.IsCurrentRun(run))
        {
            analysis.Fail(ProcessingConstants.ErrorCodes.Unexpected, _clock.Now);
            await _analysisRepository.UpdateAsync(analysis, cancellationToken: cancellationToken);
        }

        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
