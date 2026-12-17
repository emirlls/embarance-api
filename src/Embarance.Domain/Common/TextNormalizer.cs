using System;
using System.Linq;
using Volo.Abp;

namespace Embarance.Common;

/// <summary>Deterministic clean-up of free text and identifiers before they are stored.</summary>
public static class TextNormalizer
{
    /// <summary>Trims the value; blank becomes <c>null</c>. Throws when the trimmed value is longer than allowed.</summary>
    public static string? Optional(string? value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Check.Length(value.Trim(), parameterName, maxLength);
    }

    /// <summary>Turkish plates are compared without spaces or dashes and in upper case: "34 abc 123" → "34ABC123".</summary>
    public static string? PlateNumber(string? value, string parameterName, int maxLength)
    {
        var compact = value is null
            ? null
            : new string(value.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();

        return Optional(compact, parameterName, maxLength);
    }

    /// <summary>Dates are stored in UTC; a value without a kind is taken as UTC already.</summary>
    public static DateTime? Utc(DateTime? value) => value?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value!.Value, DateTimeKind.Utc)
    };
}
