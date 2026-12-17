using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Tenancy;

namespace Embarance.Fakes;

/// <summary>Records the organizations it was asked to open; tenants live in the host database.</summary>
public class RecordingOrganizationProvisioner : IOrganizationProvisioner
{
    public List<(string Code, Guid AdminUserId)> Opened { get; } = [];

    public Task<Guid> OpenAsync(string code, Guid adminUserId)
    {
        Opened.Add((code, adminUserId));
        return Task.FromResult(Guid.NewGuid());
    }
}
