using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Tenancy;

namespace Embarance.Fakes;

/// <summary>Records the organizations it was asked to open; tenants and users live in the host database.</summary>
public class RecordingOrganizationProvisioner : IOrganizationProvisioner
{
    public List<(string Code, string AdminEmail, string AdminPassword)> Opened { get; } = [];

    public Task<Guid> OpenAsync(string code, string adminEmail, string adminPassword)
    {
        Opened.Add((code, adminEmail, adminPassword));
        return Task.FromResult(Guid.NewGuid());
    }
}
