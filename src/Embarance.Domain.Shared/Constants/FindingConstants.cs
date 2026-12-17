using System;

namespace Embarance.Constants;

public static class FindingConstants
{
    public const int SubjectMaxLength = 1000;
    public const int FingerprintMaxLength = 1200;
    public const int RuleCodeMaxLength = 64;
    public const int ReviewNoteMaxLength = 1000;

    /// <summary>Changes that come together (several uploads) are analyzed once, this long after the last one.</summary>
    public static readonly TimeSpan AnalysisDelay = TimeSpan.FromSeconds(10);

    /// <summary>A run that throws (the database, a bug) is tried this often, 30 s doubling, before it is failed.</summary>
    public const int MaxAnalysisAttempts = 3;

    public static readonly TimeSpan RetryBaseDelay = TimeSpan.FromSeconds(30);

    /// <summary>How long a running analysis belongs to its worker: longer than the summary call may take.</summary>
    public static readonly TimeSpan AnalysisLease = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Dates on the claim record are stored in UTC; documents state local dates. Turkey has kept UTC+3 all year since 2016.
    /// </summary>
    public static readonly TimeSpan ClaimTimeZoneOffset = TimeSpan.FromHours(3);

    public const int SummarySentenceMaxLength = 400;
    public const int MaxSummarySentences = 6;
    public const int SummaryWarningMaxLength = 64;
}
