using System;
using Embarance.Enums;

namespace Embarance.Dtos.Claims;

public class ClaimStatusHistoryDto
{
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }
}
