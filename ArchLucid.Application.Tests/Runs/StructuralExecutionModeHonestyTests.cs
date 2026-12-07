using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class StructuralExecutionModeHonestyTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(StructuralExecutionMode.Simulator, false)]
    [InlineData(StructuralExecutionMode.Fallback, false)]
    [InlineData(StructuralExecutionMode.Mixed, false)]
    [InlineData(StructuralExecutionMode.Real, true)]
    public void ShouldTreatRunAsLiveModel_only_real_is_true(StructuralExecutionMode? mode, bool expected)
    {
        StructuralExecutionModeHonesty.ShouldTreatRunAsLiveModel(mode).Should().Be(expected);
    }

    [Fact]
    public void DisplayLabelMatchesPersistedMode_rejects_upgraded_real_label()
    {
        StructuralExecutionModeHonesty
            .DisplayLabelMatchesPersistedMode(StructuralExecutionMode.Simulator, "Real")
            .Should()
            .BeFalse();
    }

    [Fact]
    public void IsBuyerRealEvidenceMode_true_only_for_real()
    {
        StructuralExecutionModeHonesty.IsBuyerRealEvidenceMode(StructuralExecutionMode.Real).Should().BeTrue();
        StructuralExecutionModeHonesty.IsBuyerRealEvidenceMode(StructuralExecutionMode.Mixed).Should().BeFalse();
    }
}
