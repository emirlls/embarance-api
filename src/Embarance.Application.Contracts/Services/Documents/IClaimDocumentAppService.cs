using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Analysis;
using Embarance.Dtos.Documents;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace Embarance.Services.Documents;

public interface IClaimDocumentAppService : IApplicationService
{
    Task<ClaimDocumentDto> UploadAsync(Guid claimId, UploadClaimDocumentDto input, CancellationToken cancellationToken = default);
    Task<ClaimDocumentDto> UploadVersionAsync(Guid id, UploadDocumentVersionDto input, CancellationToken cancellationToken = default);
    Task<ListResultDto<ClaimDocumentDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default);
    Task<ClaimDocumentDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The original file of a version; the current version when <paramref name="versionNumber"/> is omitted.</summary>
    Task<IRemoteStreamContent> DownloadAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default);

    Task<ClaimDocumentDto> ChangeCategoryAsync(Guid id, ChangeDocumentCategoryDto input, CancellationToken cancellationToken = default);
    Task<ClaimDocumentDto> RejectAsync(Guid id, RejectDocumentDto input, CancellationToken cancellationToken = default);
    Task<ClaimDocumentDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The extracted page texts of a version; the current version when <paramref name="versionNumber"/> is omitted.</summary>
    Task<ListResultDto<DocumentPageDto>> GetPagesAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default);

    /// <summary>Runs text extraction and analysis of the current version again (e.g. after a failure).</summary>
    Task<ClaimDocumentDto> ReprocessAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The newest analysis of a version (the current one when <paramref name="versionNumber"/> is omitted).</summary>
    Task<DocumentAnalysisDto> GetAnalysisAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default);

    /// <summary>The fields extracted from the current version of each of the claim's active documents.</summary>
    Task<ListResultDto<ClaimExtractedFieldDto>> GetClaimExtractedFieldsAsync(Guid claimId, CancellationToken cancellationToken = default);
}
