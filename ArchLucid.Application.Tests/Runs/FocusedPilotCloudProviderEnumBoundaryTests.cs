using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Common;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FocusedPilotCloudProviderEnumBoundaryTests
{
    [Theory]
    [InlineData(null, CloudProvider.None)]
    [InlineData(0, CloudProvider.None)]
    [InlineData(1, CloudProvider.Azure)]
    [InlineData(2, CloudProvider.Aws)]
    [InlineData(3, CloudProvider.Gcp)]
    public void HistoricalPinsKeepTheirDeclaredCloudProvider(int? ordinal, CloudProvider expected)
    {
        var run = new RunRecord { PinnedFocusedPilotCloudProvider = ordinal, PinnedFocusedPilotModeEnabled = true };

        Assert.Equal(expected, RunHeaderFocusedPilotPinFingerprint.ResolveCloudProvider(run));
        using IDisposable scope = new RunGovernanceScopePinService().BeginRestoredScope(run);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void UndefinedPinsCannotRestoreAnAuthorityScope(int ordinal)
    {
        var run = new RunRecord { PinnedFocusedPilotCloudProvider = ordinal, PinnedFocusedPilotModeEnabled = true };

        Assert.Throws<InvalidDataException>(() => RunHeaderFocusedPilotPinFingerprint.ResolveCloudProvider(run));
        Assert.Throws<InvalidDataException>(() => new RunGovernanceScopePinService().BeginRestoredScope(run));
    }
}
