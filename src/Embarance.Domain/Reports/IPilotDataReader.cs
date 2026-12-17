using System;
using System.Threading;
using System.Threading.Tasks;

namespace Embarance.Reports;

/// <summary>Reads the current tenant's records of a period, <c>[from, to)</c>, for <see cref="PilotReport"/>.</summary>
public interface IPilotDataReader
{
    Task<PilotDataset> ReadAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
