using ArchLucid.Core.InfraEvidence.Temporal;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceAwareTemporalRecollectionGate;
using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MaintenanceAwareTemporalRecollectionGateTests
{
    [Theory]
    [InlineData(Placement.InsideSingleWindow, true)]
    [InlineData(Placement.OutsideAllWindows, false)]
    [InlineData(Placement.AmbiguousOverlap, false)]
    public void Defers_only_inside_a_single_authorized_window(Placement placement, bool defer)
    {
        ShouldDeferRecollection(placement).Should().Be(defer);
    }
}