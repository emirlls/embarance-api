using System;
using System.Threading.Tasks;
using Embarance.Findings;
using Embarance.Processing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace Embarance;

[DependsOn(
    typeof(EmbaranceDomainModule),
    typeof(EmbaranceApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule)
)]
public class EmbaranceApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<DocumentProcessingOptions>(configuration.GetSection(DocumentProcessingOptions.SectionName));

        context.Services.AddHttpClient(ProcessingServiceClient.HttpClientName, (provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<DocumentProcessingOptions>>().Value;
            client.BaseAddress = new Uri(options.ServiceUrl.TrimEnd('/') + "/");
            client.Timeout = options.RequestTimeout;
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<DocumentProcessingWorker>();
        await context.AddBackgroundWorkerAsync<ClaimAnalysisWorker>();
    }
}
