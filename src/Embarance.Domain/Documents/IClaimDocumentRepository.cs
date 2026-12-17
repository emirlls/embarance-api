using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Documents;

public interface IClaimDocumentRepository : IRepository<ClaimDocument, Guid>
{
    /// <summary>The documents of a claim with their versions, newest first.</summary>
    Task<List<ClaimDocument>> GetListByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default);
}
