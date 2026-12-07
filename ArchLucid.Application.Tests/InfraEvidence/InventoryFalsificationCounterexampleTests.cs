using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.ArchitectureIntelligence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InventoryFalsificationCounterexampleTests
{
    private static readonly Guid ResourceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid SnapshotId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ResourceRowId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public void PublicNetworkAccess_verified_maps_to_survived()
    {
        PublicNetworkAccessVerification verification = CreateNetworkVerification(
            PublicNetworkAccessVerificationOutcome.Verified);

        InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(verification, hasResourceBinding: true);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.SurvivedWithinTestedScope);
        probe.Verification.Should().BeSameAs(verification);
    }

    [Fact]
    public void PublicNetworkAccess_contradicted_maps_to_refuted()
    {
        PublicNetworkAccessVerification verification = CreateNetworkVerification(
            PublicNetworkAccessVerificationOutcome.Contradicted);

        InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(verification, hasResourceBinding: true);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Refuted);
    }

    [Fact]
    public void PublicNetworkAccess_unverified_with_binding_is_untestable()
    {
        PublicNetworkAccessVerification verification = CreateNetworkVerification(
            PublicNetworkAccessVerificationOutcome.Unverified);

        InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(verification, hasResourceBinding: true);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Untestable);
    }

    [Fact]
    public void PublicNetworkAccess_missing_verification_without_binding_requires_human_review()
    {
        InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(null, hasResourceBinding: false);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.HumanReviewRequired);
        probe.Verification.Should().BeNull();
    }

    [Fact]
    public void PublicNetworkAccess_incomplete_evidence_with_binding_is_untestable()
    {
        PublicNetworkAccessVerification verification = new(
            ResourceId,
            PublicNetworkAccessVerificationOutcome.Verified,
            SnapshotId: null,
            CapturedUtc: null);

        InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(verification, hasResourceBinding: true);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Untestable);
    }

    [Fact]
    public void StorageMinimumTls_empty_expected_resource_requires_human_review()
    {
        InventoryFalsificationProbe probe =
            StorageInventoryCounterexample.EvaluateMinimumTls(Guid.Empty, observation: null);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.HumanReviewRequired);
        probe.StorageMinimumTls.Should().BeNull();
    }

    [Fact]
    public void StorageMinimumTls_wrong_cloud_resource_is_untestable()
    {
        StorageMinimumTlsVerification observation = CreateBoundMinimumTls(
            Guid.NewGuid(),
            StorageMinimumTlsOutcome.Verified,
            observedVersion: StorageMinimumTlsVerification.ExpectedVersion);

        InventoryFalsificationProbe probe =
            StorageInventoryCounterexample.EvaluateMinimumTls(ResourceId, observation);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Untestable);
        probe.StorageMinimumTls.Should().BeNull();
    }

    [Fact]
    public void StorageMinimumTls_verified_maps_to_survived()
    {
        StorageMinimumTlsVerification observation = CreateBoundMinimumTls(
            ResourceId,
            StorageMinimumTlsOutcome.Verified,
            observedVersion: StorageMinimumTlsVerification.ExpectedVersion);

        InventoryFalsificationProbe probe =
            StorageInventoryCounterexample.EvaluateMinimumTls(ResourceId, observation);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.SurvivedWithinTestedScope);
        probe.StorageMinimumTls.Should().BeSameAs(observation);
    }

    [Fact]
    public void StorageSharedKey_contradicted_maps_to_refuted()
    {
        StorageSharedKeyVerification observation = CreateBoundSharedKey(
            ResourceId,
            StorageSharedKeyVerificationOutcome.Contradicted,
            observedEnabled: true);

        InventoryFalsificationProbe probe =
            StorageInventoryCounterexample.EvaluateSharedKey(ResourceId, observation);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Refuted);
        probe.StorageSharedKeyAccess.Should().BeSameAs(observation);
    }

    [Fact]
    public void StorageSharedKey_null_observation_is_untestable()
    {
        InventoryFalsificationProbe probe =
            StorageInventoryCounterexample.EvaluateSharedKey(ResourceId, observation: null);

        probe.Outcome.Should().Be(InventoryFalsificationOutcome.Untestable);
    }

    private static PublicNetworkAccessVerification CreateNetworkVerification(
        PublicNetworkAccessVerificationOutcome outcome) =>
        new(ResourceId, outcome, SnapshotId, DateTime.UtcNow)
        {
            Evidence = new PublicNetworkAccessVerificationEvidence(
                "v1",
                TenantId,
                WorkspaceId,
                ProjectId,
                ResourceRowId,
                "publicNetworkAccess",
                24),
        };

    private static StorageMinimumTlsVerification CreateBoundMinimumTls(
        Guid cloudResourceId,
        StorageMinimumTlsOutcome outcome,
        string observedVersion) =>
        new(cloudResourceId, outcome, SnapshotId, DateTime.UtcNow, ResourceRowId, observedVersion)
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static StorageSharedKeyVerification CreateBoundSharedKey(
        Guid cloudResourceId,
        StorageSharedKeyVerificationOutcome outcome,
        bool observedEnabled) =>
        new(cloudResourceId, outcome, SnapshotId, DateTime.UtcNow, ResourceRowId)
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            ObservedEnabled = observedEnabled,
        };
}
