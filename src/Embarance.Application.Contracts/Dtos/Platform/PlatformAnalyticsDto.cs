using System;
using System.Collections.Generic;
using Embarance.Dtos.Reports;

namespace Embarance.Dtos.Platform;

public class PlatformAnalyticsDto
{
    /// <summary>The pilot measurements over every organization together.</summary>
    public PilotMetricsDto Overall { get; set; } = default!;

    /// <summary>The key rates of each organization, every organization listed.</summary>
    public List<OrganizationMetricsDto> ByOrganization { get; set; } = [];
}

public class OrganizationMetricsDto
{
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = default!;
    public int DocumentsUploaded { get; set; }
    public int DocumentsCompleted { get; set; }
    public double? TextExtractionSuccessRate { get; set; }
    public double? FieldCorrectionRate { get; set; }
    public double? FindingFalsePositiveRate { get; set; }
    public double? AverageCompletionSeconds { get; set; }
}
