using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Documents;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Volo.Abp.BlobStoring;

namespace Embarance.HealthChecks;

/// <summary>Writes and removes a probe file: proves the document volume is mounted and writable.</summary>
public class DocumentStorageHealthCheck : IHealthCheck
{
    private const string ProbeName = "health/probe";

    private readonly IBlobContainer<ClaimDocumentContainer> _container;

    public DocumentStorageHealthCheck(IBlobContainer<ClaimDocumentContainer> container)
    {
        _container = container;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _container.SaveAsync(ProbeName, [1], overrideExisting: true, cancellationToken);
            await _container.DeleteAsync(ProbeName, cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Document storage is not writable.", exception);
        }
    }
}
