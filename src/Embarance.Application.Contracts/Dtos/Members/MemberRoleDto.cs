using System.ComponentModel.DataAnnotations;
using Embarance.Enums;

namespace Embarance.Dtos.Members;

public class MemberRoleDto
{
    [EnumDataType(typeof(EmbaranceRole))]
    public EmbaranceRole Role { get; set; }
}
