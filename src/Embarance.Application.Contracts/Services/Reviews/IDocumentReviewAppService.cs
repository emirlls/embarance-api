using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reviews;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Reviews;

/// <summary>A person checks what the model read from a document: confirms, corrects or rejects each value.</summary>
public interface IDocumentReviewAppService : IApplicationService
{
    Task<DocumentReviewDto> GetAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Adds a decision on one field; the model's value is kept and the claim is analyzed again.</summary>
    Task<DocumentReviewDto> DecideFieldAsync(Guid documentId, DecideFieldDto input, CancellationToken cancellationToken = default);

    /// <summary>Takes the document out of review once every doubtful field has a decision.</summary>
    Task<DocumentReviewDto> CompleteAsync(Guid documentId, CancellationToken cancellationToken = default);
}
