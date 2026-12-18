using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Embarance.Dtos.Platform;

/// <summary>The last <see cref="Days"/> days, today included.</summary>
public class PlatformPeriodInput : IValidatableObject
{
    public static readonly IReadOnlyList<int> AllowedDays = [7, 30, 90];

    public int Days { get; set; } = 30;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!System.Linq.Enumerable.Contains(AllowedDays, Days))
        {
            yield return new ValidationResult("The period is 7, 30 or 90 days.", [nameof(Days)]);
        }
    }
}
