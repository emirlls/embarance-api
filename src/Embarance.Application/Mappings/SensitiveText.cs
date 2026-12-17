using System.Linq;
using System.Text.RegularExpressions;
using Embarance.Analysis;

namespace Embarance.Mappings;

/// <summary>
/// Hides highly sensitive values (T.C. kimlik no) in free text: page texts and source quotes, which hold them whatever
/// field they were read for. OCR often groups the digits ("100 000 001 46"), so single spaces and dots between them are
/// allowed. Only numbers with a valid checksum are touched, so amounts and phone numbers stay readable.
/// </summary>
public static partial class SensitiveText
{
    private const int VisibleTailLength = 4;

    public static string Mask(string value)
        => value.Length <= VisibleTailLength
            ? new string('*', value.Length)
            : new string('*', value.Length - VisibleTailLength) + value[^VisibleTailLength..];

    public static string MaskNationalIds(string text)
        => ElevenDigits().Replace(text, match =>
        {
            var digits = string.Concat(match.Value.Where(char.IsDigit));
            return FieldValueNormalizer.IsValidNationalId(digits) ? MaskDigits(match.Value) : match.Value;
        });

    /// <summary>Hides every digit but the last four, keeping the separators where they are.</summary>
    private static string MaskDigits(string value)
    {
        var chars = value.ToCharArray();
        var visible = VisibleTailLength;
        for (var i = chars.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(chars[i]))
            {
                continue;
            }

            if (visible > 0)
            {
                visible--;
            }
            else
            {
                chars[i] = '*';
            }
        }

        return new string(chars);
    }

    [GeneratedRegex(@"(?<![\d.])[1-9](?:[ .]?\d){10}(?![ .]?\d)")]
    private static partial Regex ElevenDigits();
}
