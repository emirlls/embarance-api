using System;
using System.IO;
using System.Threading.Tasks;
using Embarance.Dtos.Claims;
using Embarance.Dtos.Documents;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Security;
using Embarance.Services.Claims;
using Embarance.Services.Documents;
using Volo.Abp.Content;

namespace Embarance;

public abstract class EmbaranceApplicationTestBase : EmbaranceTestBase<EmbaranceApplicationTestModule>
{
    protected static readonly byte[] PdfContent = [.. "%PDF-1.7\n"u8.ToArray(), 1, 2, 3];
    protected static readonly byte[] OtherPdfContent = [.. "%PDF-1.7\n"u8.ToArray(), 4, 5, 6];
    protected static readonly byte[] PngContent = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

    protected IClaimFileAppService ClaimAppService => GetRequiredService<IClaimFileAppService>();
    protected IClaimDocumentAppService DocumentAppService => GetRequiredService<IClaimDocumentAppService>();
    protected InMemoryBlobProvider Blobs => GetRequiredService<InMemoryBlobProvider>();
    protected RecordingDocumentUploadedHandler UploadedEvents => GetRequiredService<RecordingDocumentUploadedHandler>();

    protected async Task<ClaimFileDetailDto> CreateClaimAsync(TestUser? as_ = null, string plate = "34 ABC 123")
    {
        using (LoginAs(as_ ?? TestUsers.Manager))
        {
            return await ClaimAppService.CreateAsync(new CreateClaimFileDto { PolicyNumber = "POL-1", PlateNumber = plate });
        }
    }

    protected static IRemoteStreamContent File(byte[] content, string fileName = "tutanak.pdf")
        => new RemoteStreamContent(new MemoryStream(content), fileName, "application/octet-stream");

    protected async Task<ClaimDocumentDto> UploadAsync(Guid claimId, byte[]? content = null, string fileName = "tutanak.pdf",
        TestUser? as_ = null, DocumentCategory category = DocumentCategory.Unknown)
    {
        using (LoginAs(as_ ?? TestUsers.Manager))
        {
            return await DocumentAppService.UploadAsync(claimId,
                new UploadClaimDocumentDto { File = File(content ?? PdfContent, fileName), Category = category });
        }
    }
}
