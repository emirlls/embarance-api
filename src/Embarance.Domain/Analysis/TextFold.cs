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

    /// <summary>
    /// <see cref="Fold"/> without Turkish letter marks (ş, ç, ğ, ö, ü, â, î, û), for names that OCR or a form wrote in
    /// plain letters: "ŞAHİN" and "SAHIN" are the same person.
    /// </summary>
    public static string FoldName(string text)
    {
        var folded = Fold(text).ToCharArray();
        for (var i = 0; i < folded.Length; i++)
        {
            folded[i] = folded[i] switch
            {
                'ş' => 's', 'ç' => 'c', 'ğ' => 'g', 'ö' => 'o', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u',
                var c => c
            };
        }

        return new string(folded);
    }

    public static bool Contains(string text, string part)
    {
        var folded = Fold(part);
        if (folded.Length == 0)
        {
            // Symbols (₺, €, $) have no letters to fold: they must stand in the text as written.
            var symbol = part.Trim();
            return symbol.Length > 0 && text.Contains(symbol, System.StringComparison.Ordinal);
        }

        return $" {Fold(text)} ".Contains($" {folded} ");
    }

    public static bool HasText(string text) => text.Any(char.IsLetterOrDigit);
}
