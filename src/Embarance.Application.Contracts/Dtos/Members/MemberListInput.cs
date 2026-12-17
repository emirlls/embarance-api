using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Members;

public class MemberListInput : PagedResultRequestDto
{
    /// <summary>Part of the user name, name, surname or e-mail address.</summary>
    public string? Filter { get; set; }
}
