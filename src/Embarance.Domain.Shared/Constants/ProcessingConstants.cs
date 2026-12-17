using System;

namespace Embarance.Constants;

public static class ProcessingConstants
{
    /// <summary>Attempts of a text extraction job.</summary>
    public const int MaxAttempts = 3;

    /// <summary>
    /// Attempts of an analysis job: more, so a model runtime that restarts or is still pulling its model (several
    /// minutes) does not fail a document whose text is already there. 30 s doubling: about 15 minutes in all.
    /// </summary>
    public const int MaxAnalysisAttempts = 6;

    public static int MaxAttemptsFor(Enums.ProcessingStage stage)
        => stage == Enums.ProcessingStage.Analysis ? MaxAnalysisAttempts : MaxAttempts;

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

    /// <summary>Page text sent for analysis (the processing service's limit); later pages are left out, for review.</summary>
    public const int MaxAnalysisCharacters = 200_000;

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

        /// <summary>Only the first part of a long document was given to the model.</summary>
        public const string TextTruncatedForModel = "TextTruncatedForModel";

        /// <summary>The model gave no valid answer; only rule results are there.</summary>
        public const string ModelAnswerInvalid = "ModelAnswerInvalid";
    }
}
