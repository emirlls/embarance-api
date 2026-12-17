using Embarance.Repositories.Findings;
using Embarance.Findings;
using Embarance.Analysis;
using Embarance.Repositories.Analysis;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Identity;
using Embarance.Repositories.Claims;
using Embarance.Repositories.Identity;
using Embarance.Repositories.Documents;
using Embarance.Processing;
using Embarance.Repositories.Processing;
using Embarance.Repositories.Reviews;
using Embarance.Reviews;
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
            options.AddRepository<OrganizationMembership, EfCoreOrganizationMembershipRepository>();
            options.AddRepository<ClaimNumberSequence, EfCoreClaimNumberSequenceRepository>();
            options.AddRepository<ClaimDocument, EfCoreClaimDocumentRepository>();
            options.AddRepository<DocumentProcessingJob, EfCoreDocumentProcessingJobRepository>();
            options.AddRepository<DocumentPage, EfCoreDocumentPageRepository>();
            options.AddRepository<DocumentAnalysis, EfCoreDocumentAnalysisRepository>();
            options.AddRepository<ClaimFinding, EfCoreClaimFindingRepository>();
            options.AddRepository<ClaimAnalysis, EfCoreClaimAnalysisRepository>();
            options.AddRepository<ClaimRequirementSet, EfCoreClaimRequirementSetRepository>();
            options.AddRepository<FieldDecision, EfCoreFieldDecisionRepository>();
            options.AddRepository<ClaimNote, EfCoreClaimNoteRepository>();
            options.AddRepository<ClaimTask, EfCoreClaimTaskRepository>();
        });
    }
}
