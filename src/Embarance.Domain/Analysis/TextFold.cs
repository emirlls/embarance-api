using System.Linq;
using System.Text;

namespace Embarance.Analysis;

/// <summary>
/// Case-, punctuation- and space-insensitive form of a text, used to check that a quoted source is really on a page.
/// Turkish dotted and dotless i fold to the same letter, because OCR and models confuse them.
/// </summary>
public static class TextFold
{
    public static string Fold(string text)
    {
        var lowered = text.Replace('İ', 'i').Replace('I', 'i').Replace('ı', 'i').ToLowerInvariant();
        var builder = new StringBuilder(lowered.Length);
        foreach (var c in lowered)
        {
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', System.StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool Contains(string text, string part)
    {
        var folded = Fold(part);
        return folded.Length > 0 && $" {Fold(text)} ".Contains($" {folded} ");
    }

    public static bool HasText(string text) => text.Any(char.IsLetterOrDigit);
}
