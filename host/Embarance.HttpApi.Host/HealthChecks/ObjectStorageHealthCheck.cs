using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Documents;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Volo.Abp.BlobStoring;

namespace Embarance.HealthChecks;

/// <summary>Asks the object store whether a probe object exists: proves MinIO is reachable and the credentials work.</summary>
public class ObjectStorageHealthCheck : IHealthCheck
{
    private const string ProbeObjectName = "health/probe";

    private readonly IBlobContainer<ClaimDocumentContainer> _container;

    public ObjectStorageHealthCheck(IBlobContainer<ClaimDocumentContainer> container)
    {
        _container = container;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _container.ExistsAsync(ProbeObjectName, cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Object storage is not reachable.", exception);
        }
    }
}
