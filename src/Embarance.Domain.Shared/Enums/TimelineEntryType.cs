namespace Embarance.Enums;

/// <summary>What happened on a claim, as the timeline shows it.</summary>
public enum TimelineEntryType
{
    StatusChanged = 0,
    DocumentUploaded = 1,
    DocumentVersionUploaded = 2,
    DocumentRejected = 3,
    DocumentReviewCompleted = 4,
    FieldDecided = 5,
    FindingReviewed = 6,
    NoteAdded = 7,
    TaskCreated = 8,
    TaskCompleted = 9,
    TaskCancelled = 10
}
