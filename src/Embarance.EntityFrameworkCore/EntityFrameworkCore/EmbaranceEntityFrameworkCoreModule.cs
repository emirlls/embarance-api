using Embarance.Analysis;
using Embarance.Repositories.Analysis;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Repositories.Claims;
using Embarance.Repositories.Documents;
using Embarance.Processing;
using Embarance.Repositories.Processing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace Embarance.EntityFrameworkCore;

[DependsOn(
    typeof(EmbaranceDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class EmbaranceEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<EmbaranceDbContext>(options =>
        {
            options.AddRepository<ClaimFile, EfCoreClaimFileRepository>();
            options.AddRepository<ClaimNumberSequence, EfCoreClaimNumberSequenceRepository>();
            options.AddRepository<ClaimDocument, EfCoreClaimDocumentRepository>();
            options.AddRepository<DocumentProcessingJob, EfCoreDocumentProcessingJobRepository>();
            options.AddRepository<DocumentPage, EfCoreDocumentPageRepository>();
            options.AddRepository<DocumentAnalysis, EfCoreDocumentAnalysisRepository>();
        });
    }
}
