using System;
using System.Collections.Generic;

namespace Embarance.Dtos.Platform;

/// <summary>The platform at a glance; "new" and "uploaded" counts cover the requested period.</summary>
public class PlatformOverviewDto
{
    public int Organizations { get; set; }
    public int NewOrganizations { get; set; }
    public int Accounts { get; set; }
    public int NewAccounts { get; set; }
    public int Claims { get; set; }
    public int Documents { get; set; }
    public int DocumentsUploaded { get; set; }

    /// <summary>One entry per day of the period, oldest first, days without uploads included.</summary>
    public List<DailyCountDto> UploadsByDay { get; set; } = [];

    /// <summary>The ten organizations with the most claims, most first.</summary>
    public List<OrganizationCountDto> ClaimsByOrganization { get; set; } = [];

    public List<RecentOrganizationDto> RecentOrganizations { get; set; } = [];
    public List<RecentAccountDto> RecentAccounts { get; set; } = [];
}

public class DailyCountDto
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class OrganizationCountDto
{
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = default!;
    public int Count { get; set; }
}

public class RecentOrganizationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
}

public class RecentAccountDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string Email { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
}
