using System;

namespace Embarance.Dtos.Claims;

public class ClaimFileDetailDto : ClaimFileDto
{
    public string? IncidentLocation { get; set; }
    public string? Description { get; set; }
    public Guid? CreatorId { get; set; }
    public DateTime? LastModificationTime { get; set; }
}
