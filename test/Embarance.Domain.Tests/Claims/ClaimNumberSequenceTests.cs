using System;
using Shouldly;
using Xunit;

namespace Embarance.Claims;

public class ClaimNumberSequenceTests
{
    [Fact]
    public void Next_hands_out_consecutive_numbers()
    {
        var sequence = new ClaimNumberSequence(Guid.NewGuid(), Guid.NewGuid(), 2026);

        sequence.Next().ShouldBe("CLM-2026-000001");
        sequence.Next().ShouldBe("CLM-2026-000002");
    }
}
