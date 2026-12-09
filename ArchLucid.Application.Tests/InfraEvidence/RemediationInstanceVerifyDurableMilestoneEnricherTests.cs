using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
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

    [Fact]
    public void Enrich_marks_correlated_peer_verified_when_peer_observation_is_included()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid patternVersionId = Guid.NewGuid();
        Guid verifyingId = Guid.NewGuid();
        Guid peerId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();
        Guid peerResourceId = Guid.NewGuid();
        Guid executionSnapshotId = Guid.NewGuid();
        Guid peerExecutionSnapshotId = Guid.NewGuid();
        Guid verificationSnapshotId = Guid.NewGuid();
        Guid peerVerificationSnapshotId = Guid.NewGuid();
        DateTime executionUtc = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);
        DateTime verificationUtc = executionUtc.AddMinutes(5);
        DateTime peerVerifiedUtc = executionUtc.AddMinutes(3);

        RemediationInstanceRecord verifying = new()
        {
            InstanceId = verifyingId,
            CloudResourceId = resourceId,
            PatternVersionId = patternVersionId,
        };

        RemediationInstanceRecord peer = new()
        {
            InstanceId = peerId,
            CloudResourceId = peerResourceId,
            PatternVersionId = patternVersionId,
            Status = RemediationInstanceStatus.Verified,
            ExecutionSnapshotId = peerExecutionSnapshotId,
            ChangeImplementedUtc = executionUtc,
            VerificationSnapshotId = peerVerificationSnapshotId,
            VerifiedUtc = peerVerifiedUtc,
            VerificationResultJson = $$"""{"passed":true,"verificationSnapshotId":"{{peerVerificationSnapshotId:D}}"}""",
        };

        string enriched = RemediationInstanceVerifyDurableMilestoneEnricher.Enrich(
            """{"passed":true,"failures":[]}""",
            scope,
            verifying,
            verificationPassed: true,
            verificationSnapshotId,
            executionSnapshotId,
            executionUtc,
            verificationUtc,
            advisory: null,
            correlatedInstances: [verifying, peer]);

        using JsonDocument json = JsonDocument.Parse(enriched);
        JsonElement instances = json.RootElement.GetProperty("durableMilestone").GetProperty("evaluation").GetProperty("instances");
        Dictionary<string, string> statuses = instances.EnumerateArray().ToDictionary(
            row => row.GetProperty("instanceId").GetString()!,
            row => row.GetProperty("milestoneStatus").GetString()!);

        statuses[verifyingId.ToString("D")].Should().Be(DurableRemediationMilestoneStatus.Verified);
        statuses[peerId.ToString("D")].Should().Be(DurableRemediationMilestoneStatus.Verified);
    }
}