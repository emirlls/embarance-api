using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace Embarance.Processing;

/// <summary>Runs due processing jobs at a fixed interval.</summary>
public class DocumentProcessingWorker : AsyncPeriodicBackgroundWorkerBase
{
    public DocumentProcessingWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory,
        IOptions<DocumentProcessingOptions> options) : base(timer, serviceScopeFactory)
    {
        Timer.Period = (int)options.Value.WorkerPeriod.TotalMilliseconds;
    }

    private bool _backfilled;

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        if (!_backfilled)
        {
            await workerContext.ServiceProvider.GetRequiredService<AnalysisBackfill>()
                .QueueMissingAsync(workerContext.CancellationToken);
            _backfilled = true;
        }

        await workerContext.ServiceProvider.GetRequiredService<DocumentProcessingJobRunner>()
            .RunDueJobsAsync(workerContext.CancellationToken);
    }
}
