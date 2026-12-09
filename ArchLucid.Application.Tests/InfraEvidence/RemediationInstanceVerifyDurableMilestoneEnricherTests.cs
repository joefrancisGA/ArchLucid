using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using System.Text.Json;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class RemediationInstanceVerifyDurableMilestoneEnricherTests
{
    [Fact]
    public void Enrich_persists_durable_milestone_evaluation_on_verify_json()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid instanceId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();
        Guid executionSnapshotId = Guid.NewGuid();
        Guid verificationSnapshotId = Guid.NewGuid();
        DateTime executionUtc = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);
        DateTime verificationUtc = executionUtc.AddMinutes(5);

        RemediationInstanceRecord instance = new()
        {
            InstanceId = instanceId,
            CloudResourceId = resourceId,
            PatternVersionId = Guid.NewGuid(),
        };

        string enriched = RemediationInstanceVerifyDurableMilestoneEnricher.Enrich(
            """{"passed":true,"failures":[]}""",
            scope,
            instance,
            verificationPassed: true,
            verificationSnapshotId,
            executionSnapshotId,
            executionUtc,
            verificationUtc,
            advisory: null);

        using JsonDocument json = JsonDocument.Parse(enriched);
        json.RootElement.TryGetProperty("durableMilestone", out JsonElement durable).Should().BeTrue();
        durable.TryGetProperty("evaluation", out JsonElement evaluation).Should().BeTrue();
        JsonElement instanceRow = evaluation.GetProperty("instances").EnumerateArray().Should().ContainSingle().Subject;
        instanceRow.GetProperty("milestoneStatus").GetString().Should().Be(DurableRemediationMilestoneStatus.Verified);
    }
}