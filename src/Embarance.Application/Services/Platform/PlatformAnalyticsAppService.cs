using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Permissions.Platform;
using Embarance.Reports;
using Embarance.Services.Reports;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;

namespace Embarance.Services.Platform;

/// <summary>The pilot measurements of the whole platform, and of each organization on its own.</summary>
[Authorize(PlatformPermissions.Analytics)]
public class PlatformAnalyticsAppService : EmbaranceAppService, IPlatformAnalyticsAppService
{
    private readonly IPilotDataReader _reader;
    private readonly IOrganizationDirectory _organizations;

    public PlatformAnalyticsAppService(IPilotDataReader reader, IOrganizationDirectory organizations)
    {
        _reader = reader;
        _organizations = organizations;
    }

    public async Task<PlatformAnalyticsDto> GetAsync(PlatformPeriodInput input)
    {
        var to = Clock.Now.Date.AddDays(1);
        var from = to.AddDays(-input.Days);

        PilotReportResult overall;
        using (DataFilter.Disable<IMultiTenant>())
        {
            overall = PilotReport.Calculate(await _reader.ReadAsync(from, to));
        }

        var byOrganization = new List<OrganizationMetricsDto>();
        foreach (var organization in (await _organizations.GetAllAsync()).OrderBy(o => o.Name))
        {
            using (CurrentTenant.Change(organization.Id))
            {
                var r = PilotReport.Calculate(await _reader.ReadAsync(from, to));
                byOrganization.Add(new OrganizationMetricsDto
                {
                    OrganizationId = organization.Id,
                    Name = organization.Name,
                    DocumentsUploaded = r.DocumentVersionsUploaded,
                    DocumentsCompleted = r.DocumentVersionsCompleted,
                    TextExtractionSuccessRate = r.TextExtractionSuccessRate,
                    FieldCorrectionRate = r.FieldCorrectionRate,
                    FindingFalsePositiveRate = r.FindingFalsePositiveRate,
                    AverageCompletionSeconds = r.AverageCompletionSeconds
                });
            }
        }

        return new PlatformAnalyticsDto { Overall = PilotMetricsMapper.ToDto(overall, from, to), ByOrganization = byOrganization };
    }
}
