namespace Embarance.Enums;

public enum ClassificationMethod
{
    None = 0,
    Rule = 1,
    Model = 2,
    RuleAndModel = 3,

    /// <summary>A person chose the category; it was not classified again.</summary>
    Confirmed = 4
}
