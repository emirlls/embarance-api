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

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        await workerContext.ServiceProvider.GetRequiredService<DocumentProcessingJobRunner>()
            .RunDueJobsAsync(workerContext.CancellationToken);
    }
}
