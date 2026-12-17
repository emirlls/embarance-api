using System.Threading.Tasks;
using Embarance.Processing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace Embarance.Findings;

/// <summary>Runs due claim analyses at the processing worker's interval.</summary>
public class ClaimAnalysisWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ClaimAnalysisWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory, IOptions<DocumentProcessingOptions> options)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = (int)options.Value.WorkerPeriod.TotalMilliseconds;
    }

    private bool _backfilled;

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        if (!_backfilled)
        {
            await workerContext.ServiceProvider.GetRequiredService<ClaimAnalysisBackfill>().QueueMissingAsync(workerContext.CancellationToken);
            _backfilled = true;
        }

        await workerContext.ServiceProvider.GetRequiredService<ClaimAnalysisRunner>().RunDueAsync(workerContext.CancellationToken);
    }
}
