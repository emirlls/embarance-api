namespace Embarance.Enums;

/// <summary>A person's decision on an extracted field.</summary>
public enum FieldDecisionKind
{
    /// <summary>The value is right.</summary>
    Confirmed = 0,

    /// <summary>The value is replaced (or added when the model missed it).</summary>
    Corrected = 1,

    /// <summary>The document gives no such value: the model's value is not used.</summary>
    Rejected = 2
}
