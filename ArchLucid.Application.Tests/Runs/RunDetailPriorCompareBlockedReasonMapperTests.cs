using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailPriorCompareBlockedReasonMapperTests
{
    [Fact]
    public void Map_success_returns_null()
    {
        ScopedRunPairLoadResult loadResult = new()
        {
            Outcome = ScopedRunPairLoadOutcome.Success,
        };

        RunDetailPriorCompareBlockedReasonMapper.Map(loadResult).Should().BeNull();
    }

    [Fact]
    public void Map_pin_mismatch_returns_fingerprint_message()
    {
        ScopedRunPairLoadResult loadResult = new()
        {
            Outcome = ScopedRunPairLoadOutcome.PinFingerprintMismatch,
        };

        RunDetailPriorCompareBlockedReasonMapper.Map(loadResult)
            .Should()
            .Contain("pin fingerprints");
    }
}