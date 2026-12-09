using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationAssuranceCheckpointRuntimeTests
{
    [Fact]
    public void BuildRuntimeProjection_maps_verified_milestone_to_effective_state()
    {
        Dictionary<string, string> attribution = new(StringComparer.Ordinal) { ["alpha"] = "module.shared" };
        Dictionary<string, DurableRemediationInstanceMilestone> milestones = new(StringComparer.Ordinal)
        {
            ["alpha"] = new() { MilestoneStatus = DurableRemediationMilestoneStatus.Verified },
        };

        var checkpoint = SystemicRemediationAssuranceCheckpointBuilder.BuildRuntimeProjection(attribution, milestones);

        checkpoint.At.Should().Be(2);
        checkpoint.Instances["alpha"].State.Should().Be("effective");
        checkpoint.Instances["alpha"].Milestones.Should().Contain("runtime-effective");
    }
}