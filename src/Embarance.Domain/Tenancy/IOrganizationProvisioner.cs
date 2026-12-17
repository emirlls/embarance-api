using System;
using System.Threading.Tasks;

namespace Embarance.Tenancy;

/// <summary>Opens an organization (tenant) with its roles and an administrator, as the platform admin would.</summary>
public interface IOrganizationProvisioner
{
    /// <returns>The new organization's id.</returns>
    Task<Guid> OpenAsync(string code, string adminEmail, string adminPassword);
}
