namespace Embarance.Enums;

public enum ProcessingJobStatus
{
    /// <summary>Waiting for its first attempt or for a retry.</summary>
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3
}
