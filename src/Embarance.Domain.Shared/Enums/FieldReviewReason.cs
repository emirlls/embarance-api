namespace Embarance.Enums;

/// <summary>Why an extracted value needs a person's review before it can be relied on.</summary>
public enum FieldReviewReason
{
    None = 0,
    LowConfidence = 1,

    /// <summary>The value cannot be normalized (e.g. an impossible date or a T.C. kimlik no with a wrong checksum).</summary>
    InvalidValue = 2,

    /// <summary>The quoted source text is not on the named page.</summary>
    SourceNotFound = 3
}
