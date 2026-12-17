using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Embarance.Claims;
using Volo.Abp.Validation;

namespace Embarance.Services.Claims;

/// <summary>
/// Turns the client's sort expression into one the repository can run. Only listed fields are accepted, so a
/// sort expression can never reach other columns or inject query text.
/// </summary>
public static class ClaimFileSorting
{
    private static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["claimNumber"] = nameof(ClaimFile.ClaimNumber),
        ["creationTime"] = nameof(ClaimFile.CreationTime),
        ["incidentDate"] = nameof(ClaimFile.IncidentDate),
        ["priority"] = nameof(ClaimFile.Priority),
        ["status"] = nameof(ClaimFile.Status),
        ["slaDueAt"] = nameof(ClaimFile.SlaDueAt)
    };

    /// <returns><c>null</c> for the default order, otherwise e.g. <c>ClaimNumber desc</c>.</returns>
    public static string? Normalize(string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return null;
        }

        var parts = sorting.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var direction = parts.Length == 2 ? parts[1].ToLowerInvariant() : "asc";
        if (parts.Length > 2 || !Fields.TryGetValue(parts[0], out var field) || direction is not ("asc" or "desc"))
        {
            throw new AbpValidationException(
            [
                new ValidationResult($"Unsupported sorting '{sorting}'. Use one of: {string.Join(", ", Fields.Keys)} [asc|desc].", ["Sorting"])
            ]);
        }

        return $"{field} {direction}";
    }
}
