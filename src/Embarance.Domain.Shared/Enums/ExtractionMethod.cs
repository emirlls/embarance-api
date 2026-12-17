namespace Embarance.Enums;

public enum ExtractionMethod
{
    /// <summary>A deterministic pattern or a labelled value.</summary>
    Rule = 1,

    /// <summary>The language model, checked against the page it quoted.</summary>
    Model = 2
}
