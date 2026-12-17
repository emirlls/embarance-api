namespace Embarance.Enums;

public enum FindingReviewStatus
{
    Open = 0,

    /// <summary>A person checked it and agrees it needs action.</summary>
    Confirmed = 1,

    /// <summary>A person checked it and it needs no action (with a reason).</summary>
    Dismissed = 2
}
