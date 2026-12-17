using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Embarance.Dtos.Reports;

/// <summary>The period <c>[From, To)</c>, in UTC: documents uploaded, findings detected and reviews completed in it.</summary>
public class PilotMetricsInput : IValidatableObject
{
    public const int MaxDays = 366;

    [Required]
    public DateTime From { get; set; }

    [Required]
    public DateTime To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (To <= From)
        {
            yield return new ValidationResult("The period must end after it starts.", [nameof(To)]);
        }
        else if (To - From > TimeSpan.FromDays(MaxDays))
        {
            yield return new ValidationResult($"The period may span at most {MaxDays} days.", [nameof(From), nameof(To)]);
        }
    }
}
