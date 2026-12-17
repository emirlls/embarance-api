namespace Embarance.Enums;

public enum FindingKind
{
    MissingDocument = 1,
    MissingField = 2,
    UnreadableDocument = 3,

    /// <summary>Documents (or the claim record) state different values: a difference to review, never an accusation.</summary>
    Inconsistency = 4
}
