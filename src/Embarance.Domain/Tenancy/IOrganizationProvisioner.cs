using System;
using System.Threading.Tasks;

namespace Embarance.Tenancy;

/// <summary>Opens an organization (tenant) with an account as its first administrator.</summary>
public interface IOrganizationProvisioner
{
    /// <returns>The new organization's id.</returns>
    Task<Guid> OpenAsync(string code, Guid adminUserId);
}
