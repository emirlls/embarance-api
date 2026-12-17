using System;
using Embarance.Enums;

namespace Embarance.Claims;

/// <param name="Text">Matches claim number, external reference, policy number, plate or insured name.</param>
/// <param name="VisibleToUserId">When set, only claims assigned to this user (users without the view-all permission).</param>
public sealed record ClaimFileFilter(
    string? Text = null,
    ClaimStatus? Status = null,
    ClaimPriority? Priority = null,
    Guid? AssignedUserId = null,
    Guid? VisibleToUserId = null
);
