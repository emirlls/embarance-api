using System.Collections.Generic;
using Embarance.Findings.Rules;

namespace Embarance.Findings;

public static class ClaimRules
{
    public static readonly IReadOnlyList<IClaimRule> All =
    [
        new MissingDocumentRule(),
        new MissingFieldRule(),
        new UnreadableDocumentRule(),
        new ValueMismatchRule(),
        new OwnerMismatchRule(),
        new MultipleAmountsRule()
    ];
}
