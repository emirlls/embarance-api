using System.Text.RegularExpressions;
using Embarance.Analysis;

namespace Embarance.Mappings;

/// <summary>
/// Hides highly sensitive values (T.C. kimlik no) in free text: page texts and source quotes, which hold them whatever
/// field they were read for. Only numbers with a valid checksum are touched, so amounts and phone numbers stay readable.
/// </summary>
public static partial class SensitiveText
{
    private const int VisibleTailLength = 4;

    public static string Mask(string value)
        => value.Length <= VisibleTailLength
            ? new string('*', value.Length)
            : new string('*', value.Length - VisibleTailLength) + value[^VisibleTailLength..];

    public static string MaskNationalIds(string text)
        => ElevenDigits().Replace(text, match => FieldValueNormalizer.IsValidNationalId(match.Value) ? Mask(match.Value) : match.Value);

    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)")]
    private static partial Regex ElevenDigits();
}
