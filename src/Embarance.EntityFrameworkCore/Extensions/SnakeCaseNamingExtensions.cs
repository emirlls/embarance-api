using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Embarance.Extensions;

public static class SnakeCaseNamingExtensions
{
    /// <summary>
    /// PostgreSQL-friendly names (claim_files.tenant_id, ix_claim_files_tenant_id ...) for the entities
    /// in <paramref name="schema"/> only, so tables of other modules sharing the context keep their own names.
    /// </summary>
    public static void ApplySnakeCaseNaming(this ModelBuilder builder, string? schema)
    {
        Apply(builder.Model.GetEntityTypes().Where(e => string.Equals(e.GetSchema(), schema, StringComparison.Ordinal)));
    }

    /// <summary>
    /// Snake-cases every table, column, key, foreign key and index of the model,
    /// e.g. PermissionGrants.ProviderName becomes permission_grants.provider_name.
    /// </summary>
    public static void ApplySnakeCaseNamingToAllTables(this ModelBuilder builder)
    {
        Apply(builder.Model.GetEntityTypes());
    }

    private static void Apply(IEnumerable<IMutableEntityType> entityTypes)
    {
        var candidates = entityTypes.Where(e => e.GetTableName() is not null).ToList();

        // Types stored inside a JSON column (e.g. ABP's IdentityPasskeyData) use JSON property names, not columns;
        // only the JSON column itself is renamed.
        foreach (var jsonRoot in candidates.Where(e => e.IsMappedToJson() && e.FindOwnership()?.PrincipalEntityType.IsMappedToJson() == false))
        {
            jsonRoot.SetContainerColumnName(jsonRoot.GetContainerColumnName()!.ToSnakeCase());
        }

        var mappedTypes = candidates.Where(e => !e.IsMappedToJson()).ToList();

        // Tables and columns first: default key, foreign key and index names are derived from them.
        foreach (var entityType in mappedTypes)
        {
            entityType.SetTableName(entityType.GetTableName()!.ToSnakeCase());

            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(property.GetColumnName().ToSnakeCase());
            }
        }

        foreach (var entityType in mappedTypes)
        {
            foreach (var key in entityType.GetKeys())
            {
                key.SetName(key.GetName()!.ToSnakeCase());
            }

            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                foreignKey.SetConstraintName(foreignKey.GetConstraintName()!.ToSnakeCase());
            }

            foreach (var index in entityType.GetIndexes())
            {
                index.SetDatabaseName(index.GetDatabaseName()!.ToSnakeCase());
            }
        }
    }
}
