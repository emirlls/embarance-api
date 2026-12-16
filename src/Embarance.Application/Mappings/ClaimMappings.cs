using Embarance.Claims;
using Embarance.Dtos.Claims;

namespace Embarance.Mappings;

public static class ClaimMappings
{
    public static ClaimFileDto ToDto(this ClaimFile claim) => Fill(new ClaimFileDto(), claim);

    public static ClaimFileDetailDto ToDetailDto(this ClaimFile claim)
    {
        var dto = Fill(new ClaimFileDetailDto(), claim);
        dto.IncidentLocation = claim.IncidentLocation;
        dto.Description = claim.Description;
        dto.CreatorId = claim.CreatorId;
        dto.LastModificationTime = claim.LastModificationTime;
        return dto;
    }

    public static ClaimStatusHistoryDto ToDto(this ClaimStatusHistory history) => new()
    {
        FromStatus = history.FromStatus,
        ToStatus = history.ToStatus,
        ChangedByUserId = history.ChangedByUserId,
        Note = history.Note,
        ChangedAt = history.ChangedAt
    };

    public static ClaimDetails ToDetails(this ClaimFileDetailsInput input) => new(
        input.ExternalReference, input.PolicyNumber, input.InsuredName, input.PlateNumber,
        input.IncidentDate, input.IncidentLocation, input.Description);

    private static TDto Fill<TDto>(TDto dto, ClaimFile claim) where TDto : ClaimFileDto
    {
        dto.Id = claim.Id;
        dto.ClaimNumber = claim.ClaimNumber;
        dto.ExternalReference = claim.ExternalReference;
        dto.PolicyNumber = claim.PolicyNumber;
        dto.InsuredName = claim.InsuredName;
        dto.PlateNumber = claim.PlateNumber;
        dto.IncidentDate = claim.IncidentDate;
        dto.Status = claim.Status;
        dto.Priority = claim.Priority;
        dto.SlaDueAt = claim.SlaDueAt;
        dto.AssignedUserId = claim.AssignedUserId;
        dto.CreationTime = claim.CreationTime;
        return dto;
    }
}
