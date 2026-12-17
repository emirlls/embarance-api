namespace Embarance.Constants;

public static class DocumentConstants
{
    public const int MaxFileSizeInMegabytes = 25;
    public const long MaxFileSizeBytes = MaxFileSizeInMegabytes * 1024L * 1024L;

    /// <summary>Request limit of the upload endpoint: the file plus the multipart envelope and form fields.</summary>
    public const long RequestSizeLimitInBytes = MaxFileSizeBytes + 1024L * 1024L;

    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 128;
    public const int StorageKeyMaxLength = 512;
    public const int Sha256Length = 64;
    public const int RejectionReasonMaxLength = 1000;
}
