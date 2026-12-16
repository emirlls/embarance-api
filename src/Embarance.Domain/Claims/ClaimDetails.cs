using System;

namespace Embarance.Claims;

/// <summary>The descriptive data of a claim file that users enter or correct; validated by <see cref="ClaimFile"/>.</summary>
public sealed record ClaimDetails(
    string? ExternalReference = null,
    string? PolicyNumber = null,
    string? InsuredName = null,
    string? PlateNumber = null,
    DateTime? IncidentDate = null,
    string? IncidentLocation = null,
    string? Description = null
);
