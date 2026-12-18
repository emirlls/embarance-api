using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Embarance.Tenancy;

/// <summary>The platform's organizations (ABP tenants), whatever organization is current.</summary>
public interface IOrganizationDirectory
{
    Task<List<OrganizationInfo>> GetAllAsync();
}

public record OrganizationInfo(Guid Id, string Name, DateTime CreatedAt);
