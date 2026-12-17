using Volo.Abp.BlobStoring;

namespace Embarance.Documents;

/// <summary>Original document files; one object per version, never overwritten.</summary>
[BlobContainerName(ContainerName)]
public class ClaimDocumentContainer
{
    public const string ContainerName = "claim-documents";
}
