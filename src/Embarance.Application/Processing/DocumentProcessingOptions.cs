using System;

namespace Embarance.Processing;

/// <summary>Bound from the <c>DocumentProcessing</c> configuration section.</summary>
public class DocumentProcessingOptions
{
    public const string SectionName = "DocumentProcessing";

    /// <summary>Base address of the processing service, e.g. <c>http://ai:8000</c>.</summary>
    public string ServiceUrl { get; set; } = "http://localhost:8000";

    /// <summary>
    /// One whole extraction (a 50-page scan is OCR'd page by page). Shorter than
    /// <see cref="Constants.ProcessingConstants.Lease"/>, so a slow job is not started twice.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How often the worker looks for due jobs.</summary>
    public TimeSpan WorkerPeriod { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Jobs taken per round; they run one after another (OCR is CPU bound).</summary>
    public int BatchSize { get; set; } = 5;
}
