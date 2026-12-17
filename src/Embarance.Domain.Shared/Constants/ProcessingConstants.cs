using System;

namespace Embarance.Constants;

public static class ProcessingConstants
{
    public const int MaxAttempts = 3;

    /// <summary>Delay before the first retry; it doubles with every further attempt.</summary>
    public static readonly TimeSpan RetryBaseDelay = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long a running job belongs to its worker. Longer than the processing service's request timeout, so a job is
    /// only picked up again when its worker died.
    /// </summary>
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(15);

    /// <summary>A predicted category is applied (not confirmed) at or above this confidence.</summary>
    public const double AutoClassificationThreshold = 0.75;

    /// <summary>An extracted value below this confidence needs review.</summary>
    public const double FieldReviewThreshold = 0.75;

    /// <summary>An OCR page below this mean confidence puts the document in review.</summary>
    public const double LowOcrConfidence = 0.6;

    public const int FieldValueMaxLength = 500;
    public const int SourceTextMaxLength = 300;
    public const int FieldKeyMaxLength = 64;
    public const int ModelNameMaxLength = 128;
    public const int PromptVersionMaxLength = 64;

    public const int ErrorCodeMaxLength = 64;
    public const int EngineNameMaxLength = 64;
    public const int EngineVersionMaxLength = 64;

    /// <summary>Error codes of the .NET side; the processing service adds its own (CorruptFile, TooManyPages ...).</summary>
    public static class ErrorCodes
    {
        /// <summary>The worker stopped (restart, crash) during the last allowed attempt.</summary>
        public const string Interrupted = "Interrupted";

        /// <summary>The service did not answer in time.</summary>
        public const string Timeout = "Timeout";

        /// <summary>The service could not be reached or answered with a server error.</summary>
        public const string ServiceUnavailable = "ServiceUnavailable";

        /// <summary>The service answered with something the API does not understand.</summary>
        public const string InvalidResponse = "InvalidResponse";

        /// <summary>A newer version was uploaded, or the document was rejected/archived/deleted, before the job ran.</summary>
        public const string Superseded = "Superseded";

        /// <summary>The stored file could not be read.</summary>
        public const string FileUnavailable = "FileUnavailable";

        /// <summary>An error the worker did not expect; details are in the log.</summary>
        public const string Unexpected = "Unexpected";
    }

    /// <summary>Warnings of the processing service that send a document to human review.</summary>
    public static class Warnings
    {
        public const string NoTextFound = "NoTextFound";
        public const string LowOcrConfidence = "LowOcrConfidence";
    }
}
