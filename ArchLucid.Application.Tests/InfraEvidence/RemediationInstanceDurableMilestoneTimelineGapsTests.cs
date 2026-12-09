using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class RemediationInstanceDurableMilestoneTimelineGapsTests
{
    [Fact]
    public void TryRead_restores_persisted_timeline_advisory_gaps()
    {
        Guid instanceId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();
        string json = $$"""
            {
              "passed": true,
              "durableMilestone": {
                "milestoneStatus": "deployed",
                "timelineAdvisoryGaps": ["recurrence_superseding_deployment"],
                "evaluation": {
                  "instances": [
                    {
                      "instanceId": "{{instanceId}}",
                      "milestoneStatus": "deployed",
                      "timelineAdvisoryGaps": ["recurrence_superseding_deployment"]
                    }
                  ]
                }
              }
            }
            """;

        RemediationInstanceRecord instance = new()
        {
            InstanceId = instanceId,
            CloudResourceId = resourceId,
            VerificationResultJson = json,
            VerificationSnapshotId = Guid.NewGuid(),
        };

        DurableRemediationInstanceMilestone? milestone =
            RemediationInstanceDurableMilestoneReader.TryRead(instance, deploymentProof: null);

        milestone.Should().NotBeNull();
        milestone!.TimelineAdvisoryGaps.Should().Contain("recurrence_superseding_deployment");
    }
}