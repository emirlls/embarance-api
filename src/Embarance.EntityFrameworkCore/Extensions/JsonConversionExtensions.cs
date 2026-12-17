using System.Text.Json;
using System.Text.Json.Serialization;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Embarance.Extensions;

public static class JsonConversionExtensions
{
    /// <summary>Enums by name, so stored documents stay readable and survive reordered enum members; numbers still read.</summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>
    /// The value objects stored by <see cref="HasJsonConversion{T}"/>. They are columns, not tables, but navigation
    /// discovery (and ABP's base model configuration, which runs first) would take them for entities.
    /// Call before <c>base.OnModelCreating</c>.
    /// </summary>
    public static void IgnoreJsonValueTypes(this ModelBuilder builder)
    {
        builder.Ignore<FindingEvidence>();
        builder.Ignore<FindingReviewEntry>();
        builder.Ignore<SummaryStatement>();
        builder.Ignore<DocumentRequirement>();
    }

    /// <summary>Stores a value object (or a list of them) as one JSON document: jsonb in PostgreSQL.</summary>
    public static PropertyBuilder<T> HasJsonConversion<T>(this PropertyBuilder<T> builder) where T : class
    {
        builder.HasConversion(
                value => JsonSerializer.Serialize(value, Options),
                json => JsonSerializer.Deserialize<T>(json, Options)!,
                new ValueComparer<T>(
                    (left, right) => JsonSerializer.Serialize(left, Options) == JsonSerializer.Serialize(right, Options),
                    value => JsonSerializer.Serialize(value, Options).GetHashCode(),
                    value => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Options), Options)!))
            .HasColumnType("jsonb")
            .IsRequired();
        return builder;
    }
}
