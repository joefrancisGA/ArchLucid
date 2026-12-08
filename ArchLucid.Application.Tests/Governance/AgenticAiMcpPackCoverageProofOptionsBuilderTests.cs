using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpPackCoverageProofOptionsBuilderTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task TryBuild_returns_null_when_scope_has_no_path_backed_agent_assignments()
    {
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.0.0",
                    ComplianceRuleKeys = ["soc2-001"],
                },
            ],
        });

        Mock<IProjectScopedOperationalSecurityFindingRepository> repository = new(MockBehavior.Strict);

        PolicyPackCoverageProofOptions? options = await AgenticAiMcpPackCoverageProofOptionsBuilder
            .TryBuildAsync(
                TestScope,
                Guid.NewGuid(),
                scopeJson,
                repository.Object,
                manifestReader: null,
                cancellationToken: CancellationToken.None);

        options.Should().BeNull();
    }

    [Fact]
    public async Task TryBuild_adapts_securenow_open_findings_when_agent_path_rules_assigned()
    {
        Guid pathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid findingId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-blast-001"],
                },
            ],
        });

        Mock<IProjectScopedOperationalSecurityFindingRepository> repository = new();
        ProjectScopeKey projectScope = ProjectScopeKey.From(TestScope);

        repository
            .Setup(r => r.ListByScopeAsync(projectScope, OperationalSecurityFindingStatus.Open, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new OperationalSecurityFindingRecord
                {
                    FindingId = findingId,
                    SourceSystem = SecureNowArchitectConstants.SourceSystem,
                    Provider = CloudProvider.Azure,
                    Status = OperationalSecurityFindingStatus.Open,
                    PathId = pathId,
                },
            ]);

        repository
            .Setup(r => r.ListByScopeAsync(projectScope, OperationalSecurityFindingStatus.Recurred, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        repository
            .Setup(r => r.ListMetadataByFindingIdsInScopeAsync(
                projectScope,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(findingId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new OperationalSecurityFindingMetadataRecord
                {
                    FindingId = findingId,
                    MetadataKey = SecureNowArchitectConstants.AiAgentExposureMetadataKey,
                    MetadataValue = "true",
                },
            ]);

        PolicyPackCoverageProofOptions? options = await AgenticAiMcpPackCoverageProofOptionsBuilder
            .TryBuildAsync(
                TestScope,
                Guid.NewGuid(),
                scopeJson,
                repository.Object,
                manifestReader: null,
                cancellationToken: CancellationToken.None);

        options.Should().NotBeNull();
        options!.SecureNowPathFindings.Should().ContainSingle(finding =>
            finding.PathId == pathId
            && finding.Metadata.ContainsKey(SecureNowArchitectConstants.AiAgentExposureMetadataKey));
    }

    [Fact]
    public async Task TryBuild_sets_content_safety_when_agent_gate_requires_inventory_probe()
    {
        Guid cognitiveRowId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        Guid snapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444");

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-gate-003"],
                },
            ],
        });

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(r => r.ListSnapshotsAsync(
                TestScope,
                1,
                It.IsAny<int>(),
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((
                (IReadOnlyList<AzureInventorySnapshotRecord>)[
                    new AzureInventorySnapshotRecord { SnapshotId = snapshotId },
                ],
                1));

        inventory
            .Setup(r => r.TryGetSnapshotDetailAsync(TestScope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotDetailReadModel
            {
                Resources =
                [
                    new AzureInventoryResourceRecord
                    {
                        ResourceRowId = cognitiveRowId,
                        ResourceType = "Microsoft.CognitiveServices/accounts",
                        AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1",
                    },
                ],
                Properties =
                [
                    new AzureInventoryResourcePropertyReadModel
                    {
                        ResourceRowId = cognitiveRowId,
                        PropertyKey = "contentSafety.enabled",
                        PropertyValue = "true",
                    },
                ],
            });

        PolicyPackCoverageProofOptions? options = await AgenticAiMcpPackCoverageProofOptionsBuilder
            .TryBuildAsync(
                TestScope,
                Guid.NewGuid(),
                scopeJson,
                findingRepository: null,
                manifestReader: null,
                inventorySnapshotRepository: inventory.Object,
                cancellationToken: CancellationToken.None);

        options.Should().NotBeNull();
        options!.ContentSafetyFilterEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task TryBuild_prefers_pinned_azure_package_inventory_for_content_safety()
    {
        Guid cognitiveRowId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        Guid packageId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        Guid snapshotId = Guid.Parse("77777777-7777-7777-7777-777777777777");

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-gate-003"],
                },
            ],
        });

        Mock<IAzureInventorySnapshotRepository> inventory = new();
        inventory
            .Setup(r => r.TryGetByPackageIdAsync(TestScope, packageId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord { SnapshotId = snapshotId, PackageId = packageId });

        inventory
            .Setup(r => r.TryGetSnapshotDetailAsync(TestScope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotDetailReadModel
            {
                Resources =
                [
                    new AzureInventoryResourceRecord
                    {
                        ResourceRowId = cognitiveRowId,
                        ResourceType = "Microsoft.CognitiveServices/accounts",
                        AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1",
                    },
                ],
                Properties =
                [
                    new AzureInventoryResourcePropertyReadModel
                    {
                        ResourceRowId = cognitiveRowId,
                        PropertyKey = "contentSafety.enabled",
                        PropertyValue = "true",
                    },
                ],
            });

        inventory
            .Setup(r => r.ListSnapshotsAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("ListSnapshotsAsync should not run when pinned package resolves"));

        PolicyPackCoverageProofOptions? options = await AgenticAiMcpPackCoverageProofOptionsBuilder
            .TryBuildAsync(
                TestScope,
                Guid.NewGuid(),
                scopeJson,
                findingRepository: null,
                manifestReader: null,
                inventorySnapshotRepository: inventory.Object,
                azureEvidencePackageId: packageId,
                cancellationToken: CancellationToken.None);

        options.Should().NotBeNull();
        options!.ContentSafetyFilterEnabled.Should().BeTrue();
        inventory.Verify(
            r => r.ListSnapshotsAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}