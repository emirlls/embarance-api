using System;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Claims;

public class EfCoreClaimNumberSequenceRepository
    : EfCoreRepository<IEmbaranceDbContext, ClaimNumberSequence, Guid>, IClaimNumberSequenceRepository
{
    public EfCoreClaimNumberSequenceRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    /// <summary>
    /// One upsert statement (PostgreSQL and SQLite): the row lock it takes serializes concurrent callers until their
    /// transactions end. Table, column names and value conversions come from the EF model, so they follow its naming.
    /// </summary>
    public async Task<int> TakeNextValueAsync(Guid tenantId, int year, Guid newSequenceId, CancellationToken cancellationToken = default)
    {
        var dbContext = (DbContext)await GetDbContextAsync();
        var entityType = dbContext.Model.FindEntityType(typeof(ClaimNumberSequence))!;
        var table = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
        var sqlHelper = dbContext.GetService<ISqlGenerationHelper>();

        string Column(string property) => sqlHelper.DelimitIdentifier(entityType.FindProperty(property)!.GetColumnName(table)!);

        var lastValue = Column(nameof(ClaimNumberSequence.LastValue));
        var stamp = Column(nameof(ClaimNumberSequence.ConcurrencyStamp));
        var sql = $"""
            INSERT INTO {sqlHelper.DelimitIdentifier(table.Name, table.Schema)} AS s
                ({Column(nameof(ClaimNumberSequence.Id))}, {Column(nameof(ClaimNumberSequence.TenantId))},
                 {Column(nameof(ClaimNumberSequence.Year))}, {lastValue},
                 {Column(nameof(ClaimNumberSequence.ExtraProperties))}, {stamp})
            VALUES (@p0, @p1, @p2, 1, @p3, @p4)
            ON CONFLICT ({Column(nameof(ClaimNumberSequence.TenantId))}, {Column(nameof(ClaimNumberSequence.Year))})
            DO UPDATE SET {lastValue} = s.{lastValue} + 1, {stamp} = excluded.{stamp}
            RETURNING {lastValue} AS "Value"
            """;

        using var command = dbContext.Database.GetDbConnection().CreateCommand();
        DbParameter Parameter(string name, string property, object value)
            => entityType.FindProperty(property)!.GetRelationalTypeMapping().CreateParameter(command, name, value);

        var values = await dbContext.Database.SqlQueryRaw<int>(sql,
                Parameter("p0", nameof(ClaimNumberSequence.Id), newSequenceId),
                Parameter("p1", nameof(ClaimNumberSequence.TenantId), tenantId),
                Parameter("p2", nameof(ClaimNumberSequence.Year), year),
                Parameter("p3", nameof(ClaimNumberSequence.ExtraProperties), new ExtraPropertyDictionary()),
                Parameter("p4", nameof(ClaimNumberSequence.ConcurrencyStamp), Guid.NewGuid().ToString("N")))
            .ToListAsync(GetCancellationToken(cancellationToken));
        return values.Single();
    }
}
