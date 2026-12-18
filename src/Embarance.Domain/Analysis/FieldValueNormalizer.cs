using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Embarance.Enums;

namespace Embarance.Analysis;

/// <summary>
/// Deterministic normal forms of extracted values, so values from different documents can be compared (Faz 5) and
/// impossible values are caught instead of stored as trusted data. <c>null</c> means the value is not valid.
/// </summary>
public static partial class FieldValueNormalizer
{
    private static readonly string[] DateFormats = ["d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-M-d"];
    private const int MinYear = 1950;

    public static string? Normalize(FieldType type, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = Whitespace().Replace(value.Trim(), " ");
        return type switch
        {
            FieldType.Text => trimmed,
            FieldType.Identifier => trimmed.ToUpperInvariant(),
            FieldType.Date => Date(trimmed),
            FieldType.Time => Time(trimmed),
            FieldType.Money => Money(trimmed),
            FieldType.Currency => Currency(trimmed),
            FieldType.PlateNumber => Plate(trimmed),
            FieldType.Vin => Vin(trimmed),
            FieldType.NationalId => NationalId(trimmed),
            FieldType.Year => Year(trimmed),
            _ => null
        };
    }

    public static bool IsValidNationalId(string value)
    {
        if (!NationalIdPattern().IsMatch(value))
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();
        var tenth = ((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10;
        if (tenth < 0)
        {
            tenth += 10;
        }

        return tenth == d[9] && d.Take(10).Sum() % 10 == d[10];
    }

    private static string? Date(string value)
    {
        return DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
               && date.Year >= MinYear && date.Year <= 2100
            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;
    }

    private static string? Time(string value)
    {
        var match = TimePattern().Match(value);
        if (!match.Success)
        {
            return null;
        }

        var hour = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var minute = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        return hour < 24 && minute < 60 ? $"{hour:D2}:{minute:D2}" : null;
    }

    /// <summary>
    /// Turkish style (12.450,75) and plain (1250.5) amounts, with or without a currency before or after them
    /// (2.500,00 TL, ₺1.250); the result uses a dot and no grouping. The currency is read into its own field.
    /// </summary>
    private static string? Money(string value)
    {
        var digits = WithoutCurrency(value);
        if (digits is null)
        {
            return null;
        }

        var compact = digits.Replace(" ", string.Empty);
        if (compact.Contains(','))
        {
            // Turkish: dots group thousands, one comma before at most two decimals. "1,250.00" or "1,250" is not.
            var decimals = compact.Length - compact.LastIndexOf(',') - 1;
            if (compact.Count(c => c == ',') > 1 || compact.LastIndexOf('.') > compact.IndexOf(',') || decimals is < 1 or > 2)
            {
                return null;
            }

            compact = compact.Replace(".", string.Empty).Replace(',', '.');
        }
        else if (compact.Count(c => c == '.') > 1 || (compact.Contains('.') && compact.Length - compact.IndexOf('.') - 1 == 3))
        {
            compact = compact.Replace(".", string.Empty);
        }

        return MoneyPattern().IsMatch(compact)
               && decimal.TryParse(compact, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            ? amount.ToString("0.##", CultureInfo.InvariantCulture) // 1250,00 and 1250 compare equal
            : null;
    }

    /// <summary>The amount itself, when anything around it is a currency this normalizer knows; otherwise null.</summary>
    private static string? WithoutCurrency(string value)
    {
        var match = AmountWithCurrencyPattern().Match(value);
        if (!match.Success)
        {
            return null;
        }

        var before = match.Groups["before"].Value;
        var after = match.Groups["after"].Value;
        return (before.Length == 0 || Currency(before) is not null) && (after.Length == 0 || Currency(after) is not null)
            ? match.Groups["amount"].Value
            : null;
    }

    private static string? Currency(string value) => value.ToUpperInvariant() switch
    {
        "TL" or "TRY" or "₺" or "YTL" or "TÜRK LİRASI" => "TRY",
        "EUR" or "€" or "EURO" or "AVRO" => "EUR",
        "USD" or "$" or "DOLAR" => "USD",
        "GBP" or "£" or "STERLİN" => "GBP",
        _ => null
    };

    /// <summary>Province code 01–81, one to three letters, two to four digits; compared without spaces.</summary>
    private static string? Plate(string value)
    {
        var compact = value.Replace(" ", string.Empty).Replace("-", string.Empty).ToUpperInvariant();
        return PlatePattern().IsMatch(compact) ? compact : null;
    }

    private static string? Vin(string value)
    {
        var compact = value.Replace(" ", string.Empty).ToUpperInvariant();
        return VinPattern().IsMatch(compact) ? compact : null;
    }

    private static string? NationalId(string value)
    {
        var digits = value.Replace(" ", string.Empty);
        return IsValidNationalId(digits) ? digits : null;
    }

    private static string? Year(string value)
    {
        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
               && year >= MinYear && year <= DateTime.UtcNow.Year + 1
            ? year.ToString(CultureInfo.InvariantCulture)
            : null;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^([01]?\d|2\d)[:.]([0-5]\d)$")]
    private static partial Regex TimePattern();

    [GeneratedRegex(@"^\d+(\.\d+)?$")]
    private static partial Regex MoneyPattern();

    [GeneratedRegex(@"^(?<before>[^\d.,]*?)\s*(?<amount>\d[\d., ]*?)\s*(?<after>[^\d.,]*)$")]
    private static partial Regex AmountWithCurrencyPattern();

    [GeneratedRegex(@"^(0[1-9]|[1-7]\d|8[01])[A-Z]{1,3}\d{2,4}$")]
    private static partial Regex PlatePattern();

    [GeneratedRegex(@"^[A-HJ-NPR-Z0-9]{17}$")]
    private static partial Regex VinPattern();

    [GeneratedRegex(@"^[1-9]\d{10}$")]
    private static partial Regex NationalIdPattern();
}
