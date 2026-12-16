namespace Embarance.Enums;

/// <summary>Lifecycle of a claim file; transitions are validated by the domain's transition policy.</summary>
public enum ClaimStatus
{
    Draft = 0,
    Submitted = 1,
    DocumentsPending = 2,
    Processing = 3,
    ReviewRequired = 4,
    InReview = 5,
    WaitingForInformation = 6,
    ReadyForDecision = 7,
    Completed = 8,
    Cancelled = 9,
    ProcessingFailed = 10
}
