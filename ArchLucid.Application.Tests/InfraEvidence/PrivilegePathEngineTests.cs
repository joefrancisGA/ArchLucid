using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using ArchLucid.Persistence.Transactions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class PrivilegePathEngineTests
{
    private static readonly Guid TenantId = Guid.Parse("e1e1e1e1-e1e1-e1e1-e1e1-e1e1e1e1e1e1");
    private static readonly Guid WorkspaceId = Guid.Parse("e2e2e2e2-e2e2-e2e2-e2e2-e2e2e2e2e2e2");
    private static readonly Guid ProjectId = Guid.Parse("e3e3e3e3-e3e3-e3e3-e3e3-e3e3e3e3e3e3");
    private static readonly Guid SnapshotId = Guid.Parse("f1f1f1f1-f1f1-f1f1-f1f1-f1f1f1f1f1f1");

    private const string SubscriptionId = "11111111-1111-1111-1111-111111111111";
    private const string StorageAccountArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/worker";
    private const string UserPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    private const string ManagedIdentityPrincipalId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    private const string BlobReaderRoleDefinitionId =
        "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/2a2b9908-6ea1-4ae2-8e65-a410df84e7dd";
    private const string ContributorRoleDefinitionId =
        "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/b24988ac-6180-42a0-ab88-20f7382dd24c";
    private const string FederatedServicePrincipalId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    private const string GroupPrincipalId = "dddddddd-dddd-dddd-dddd-dddddddddddd";

    private const string CognitiveServicesArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    [Fact]
    public async Task RunAsync_ai_workload_identity_path_tags_operational_finding_metadata()
    {
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        Guid cognitiveRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        string managedIdentityPrincipalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = StorageAccountArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = Guid.NewGuid(),
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = managedIdentityRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = cognitiveRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = CognitiveServicesArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                },
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = managedIdentityRowId,
                    PropertyKey = "principalId",
                    PropertyValue = ManagedIdentityPrincipalId,
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = ManagedIdentityPrincipalId,
                    Scope = StorageAccountArm,
                    RoleDefinitionId = BlobReaderRoleDefinitionId,
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = CognitiveServicesArm,
                    ToAzureResourceId = ManagedIdentityArm,
                    RelationshipType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };

        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            scope,
            new InMemorySecurityEvidencePathRepository(),
            CreateIngestService(findingRepository));

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.FindingsIngested.Should().BeGreaterThan(0);

        OperationalSecurityFindingRecord exposureFinding = findingRepository.StoredFindings
            .Where(finding => finding.Title is not null
                && finding.Title.StartsWith("AI agent exposure:", StringComparison.OrdinalIgnoreCase))
            .Should()
            .ContainSingle()
            .Subject;

        exposureFinding.PathId.Should().NotBeNull();

        findingRepository.StoredMetadata
            .Should()
            .Contain(row => row.FindingId == exposureFinding.FindingId
                && row.MetadataKey == SecureNowArchitectConstants.AiAgentExposureMetadataKey
                && row.MetadataValue == "true");
    }

    [Fact]
    public async Task RunAsync_managed_identity_blob_reader_path_persists_path_and_finding_with_path_id()
    {
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        AzureInventorySnapshotDetailReadModel snapshot = BuildManagedIdentityBlobReaderSnapshot(
            storageRowId,
            managedIdentityRowId);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        OperationalSecurityFindingIngestService ingestService = CreateIngestService(findingRepository);

        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            scope,
            pathRepository,
            ingestService);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().BeGreaterThan(0);
        result.PathsPersisted.Should().BeGreaterThan(0);
        result.FindingsIngested.Should().BeGreaterThan(0);

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings
            .Single(f => f.Description?.Contains("managed identity", StringComparison.Ordinal) == true);
        finding.SourceSystem.Should().Be(SecureNowArchitectConstants.SourceSystem);
        finding.PathId.Should().NotBeNull();
        finding.Title.Should().StartWith("Privilege path:");
        finding.Title.Should().Contain("Role allows read");
        finding.Description.Should().Contain("Identity is assigned");

        SecurityEvidencePathRecord path = pathRepository.StoredPaths.Should()
            .ContainSingle(p => p.PathId == finding.PathId)
            .Subject;
        path.PathKind.Should().Be(PathKind.Privilege);
        path.SnapshotId.Should().Be(SnapshotId);

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathAsync(TenantId, path.PathId, CancellationToken.None);

        hops.Should().NotBeEmpty();
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.UsesIdentity);
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanAssume);
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.HasRole);
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanRead);
    }

    [Fact]
    public async Task RunAsync_federated_contributor_path_persists_federates_as_hop_and_title()
    {
        Guid storageRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        AzureInventoryFederatedCredentialRow credential = new()
        {
            Issuer = "https://token.actions.githubusercontent.com",
            Subject = "repo:example-org/example-repo:environment:production",
            PrincipalId = FederatedServicePrincipalId,
            AppId = "dddddddd-dddd-dddd-dddd-dddddddddddd",
            ProvenanceKind = ProvenanceKind.ObservedFact,
        };

        AzureInventorySnapshotDetailReadModel snapshot = BuildFederatedContributorSnapshot(
            storageRowId,
            credential);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        OperationalSecurityFindingIngestService ingestService = CreateIngestService(findingRepository);

        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            scope,
            pathRepository,
            ingestService);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsPersisted.Should().BeGreaterThan(0);

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings
            .Single(f => f.Title.StartsWith("Federated deployment identity", StringComparison.Ordinal));
        finding.Description.Should().Contain("FEDERATES_AS");
        finding.Description!.Contains("this developer", StringComparison.OrdinalIgnoreCase).Should().BeFalse();

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathAsync(TenantId, finding.PathId!.Value, CancellationToken.None);

        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.FederatesAs);
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanWrite);
    }

    [Fact]
    public async Task RunAsync_group_nested_contributor_path_persists_member_of_hop_and_title()
    {
        Guid storageRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        AzureInventorySnapshotDetailReadModel snapshot = BuildGroupNestedContributorSnapshot(storageRowId);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        OperationalSecurityFindingIngestService ingestService = CreateIngestService(findingRepository);

        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            scope,
            pathRepository,
            ingestService);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsPersisted.Should().BeGreaterThan(0);

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings
            .Single(f => f.Title.StartsWith("Group-nested privilege path", StringComparison.Ordinal));
        finding.Description.Should().Contain("Group membership was stored");

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathAsync(TenantId, finding.PathId!.Value, CancellationToken.None);

        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.MemberOf);
        hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanWrite);
    }

    [Fact]
    public void Enumerate_pim_eligibility_unknown_emits_insufficient_evidence_hop()
    {
        const string principalNode = "azure-ad://principal/eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee";
        const string scopeArm = StorageAccountArm;

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = scopeArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
                    Scope = scopeArm,
                    RoleDefinitionId = ContributorRoleDefinitionId,
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = scopeArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.DeterministicInference,
                    InferenceSource = GraphEdgeInferenceSources.PimEligibilityUnknown,
                },
            ],
        };

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        PrivilegePathCandidate candidate = candidates.Should().ContainSingle().Subject;
        candidate.HasInsufficientEvidenceHop.Should().BeTrue();
        candidate.Hops.Should().Contain(hop =>
            hop.InferenceSource == GraphEdgeInferenceSources.PimEligibilityUnknown);
    }

    [Fact]
    public void Enumerate_group_nested_contributor_path_traverses_member_of()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildGroupNestedContributorSnapshot(Guid.NewGuid());

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        PrivilegePathCandidate candidate = candidates
            .Should()
            .ContainSingle(c => c.IsGroupNestedPath)
            .Subject;
        candidate.IsGroupNestedPath.Should().BeTrue();
        candidate.Hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.MemberOf);
        candidate.Hops.Should().Contain(hop => hop.EdgeType == GraphEdgeTypes.CanWrite);
    }

    [Fact]
    public void Enumerate_contains_only_snapshot_produces_no_privilege_paths()
    {
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = StorageAccountArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = "/subscriptions/sub/resourceGroups/rg",
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.Contains,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ],
        };

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        candidates.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_finding_ingest_failure_marks_stage_unsuccessful()
    {
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot = BuildManagedIdentityBlobReaderSnapshot(
            storageRowId,
            managedIdentityRowId);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        Mock<IOperationalSecurityFindingIngestService> ingest = new(MockBehavior.Strict);
        ingest.Setup(service => service.IngestBatchAsync(
                scope,
                It.IsAny<IReadOnlyList<OperationalSecurityFindingIngestItem>>(),
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSecurityFindingBatchIngestResult
            {
                FailedCount = 1,
                IngestedCount = 0,
                Items =
                [
                    new OperationalSecurityFindingIngestItemResult
                    {
                        Index = 0,
                        Succeeded = false,
                        ErrorMessage = "forced ingest failure",
                    },
                ],
            });

        PrivilegePathEngine sut = new(
            CreateSnapshotRepository(snapshot, scope).Object,
            pathRepository,
            ingest.Object,
            new NoOpSecurityAssetAssertionRepository(),
            NullLogger<PrivilegePathEngine>.Instance,
            new NoOpSecurityEvidencePathSearchCoverageRepository());

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Finding ingest failed");
        result.PathsPersisted.Should().BeGreaterThan(0);
        result.FindingsIngested.Should().Be(0);
        pathRepository.StoredPaths.Should().NotBeEmpty();
        ingest.VerifyAll();
    }

    [Fact]
    public async Task RunAsync_foreign_tenant_returns_not_found()
    {
        ScopeContext ownerScope = CreateScope();
        ScopeContext foreignScope = new()
        {
            TenantId = Guid.Parse("99999999-9999-9999-9999-999999999999"),
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

        AzureInventorySnapshotDetailReadModel snapshot = BuildManagedIdentityBlobReaderSnapshot(
            Guid.NewGuid(),
            Guid.NewGuid());

        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            ownerScope,
            new InMemorySecurityEvidencePathRepository(),
            CreateIngestService(new InMemoryOperationalSecurityFindingRepository()));

        PrivilegePathEngineResult result = await sut.RunAsync(
            foreignScope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found");
    }

    [Fact]
    public async Task RunAsync_second_run_deduplicates_findings_and_paths()
    {
        Guid storageRowId = Guid.NewGuid();
        Guid managedIdentityRowId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        AzureInventorySnapshotDetailReadModel snapshot = BuildManagedIdentityBlobReaderSnapshot(
            storageRowId,
            managedIdentityRowId);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        OperationalSecurityFindingIngestService ingestService = CreateIngestService(findingRepository);

        PrivilegePathEngine sut = CreateEngine(
            snapshot,
            scope,
            pathRepository,
            ingestService);

        PrivilegePathEngineResult first = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        PrivilegePathEngineResult second = await sut.RunAsync(
            scope,
            SnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        first.Succeeded.Should().BeTrue();
        first.FindingsIngested.Should().BeGreaterThan(0);
        first.PathsPersisted.Should().BeGreaterThan(0);

        second.Succeeded.Should().BeTrue();
        second.PathsPersisted.Should().Be(0);
        second.FindingsDeduplicated.Should().Be(first.PathsDiscovered);
        findingRepository.StoredFindings.Should().HaveCount(first.FindingsIngested);
        pathRepository.StoredPaths.Should().HaveCount(first.PathsPersisted);
    }

    [Fact]
    public void Enumerate_unknown_role_emits_insufficient_evidence_hop()
    {
        const string principalNode = "azure-ad://principal/cccccccc-cccc-cccc-cccc-cccccccccccc";
        const string scopeArm = "/subscriptions/sub/resourceGroups/rg";

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = scopeArm,
                    ResourceType = "Microsoft.Resources/subscriptions/resourceGroups",
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = "cccccccc-cccc-cccc-cccc-cccccccccccc",
                    Scope = scopeArm,
                    RoleDefinitionId =
                        "/providers/Microsoft.Authorization/roleDefinitions/00000000-0000-0000-0000-000000000099",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = scopeArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ],
        };

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        PrivilegePathCandidate candidate = candidates.Should().ContainSingle().Subject;
        candidate.HasInsufficientEvidenceHop.Should().BeTrue();
        candidate.Hops[^1].EdgeType.Should().Be("unknown-role-actions");
    }

    [Fact]
    public void Enumerate_unknown_role_with_explicit_action_emits_concrete_action_only()
    {
        const string principalNode = "azure-ad://principal/cccccccc-cccc-cccc-cccc-cccccccccccc";
        const string scopeArm = StorageAccountArm;

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = scopeArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = "cccccccc-cccc-cccc-cccc-cccccccccccc",
                    Scope = scopeArm,
                    RoleDefinitionId =
                        "/providers/Microsoft.Authorization/roleDefinitions/00000000-0000-0000-0000-000000000099",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = scopeArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = scopeArm,
                    RelationshipType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        PrivilegePathCandidate candidate = candidates.Should().ContainSingle().Subject;
        candidate.HasInsufficientEvidenceHop.Should().BeFalse();
        candidate.Hops.Should().NotContain(hop => hop.EdgeType == "unknown-role-actions");
        candidate.Hops.Should().ContainSingle(hop => hop.EdgeType == GraphEdgeTypes.CanWrite);
    }

    [Fact]
    public void PrivilegePathEngine_is_not_a_finding_engine_plugin()
    {
        typeof(PrivilegePathEngine).Should().NotImplement<IFindingEngine>();
        typeof(PrivilegePathEngine).Should().NotImplement<IEffectfulFindingEngine>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_incomplete_identity_evidence_preserves_coverage_and_observed_paths(bool positive)
    {
        var original = BuildManagedIdentityBlobReaderSnapshot(Guid.NewGuid(), Guid.NewGuid());
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = SnapshotId,
                TenantId = TenantId,
                CaptureStatus = AzureInventoryCaptureStatus.Partial,
                WarningCount = 1,
                CompletenessWarningsJson = AzureInventorySnapshotCompletenessWarningsJson.Serialize(
                    [SecurityEvidenceAddCredentialAdapterWarnings.GraphIncomplete]),
            },
            Resources = positive ? original.Resources : [],
            Relationships = positive ? original.Relationships : [],
            Properties = positive ? original.Properties : [],
            RoleAssignments = positive ? original.RoleAssignments : [],
        };
        ScopeContext scope = CreateScope();
        InMemorySecurityEvidencePathRepository paths = new();
        InMemoryOperationalSecurityFindingRepository findings = new();
        Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new();
        coverage.Setup(r => r.ReplaceForEngineAsync(scope, SnapshotId,
                SecurityEvidencePathSearchEngineNames.Privilege,
                It.IsAny<IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var engine = CreateEngine(snapshot, scope, paths, CreateIngestService(findings), coverage.Object);
        var result = await engine.RunAsync(scope, SnapshotId, SecureNowArchitectConstants.SystemActorId);
        result.Succeeded.Should().BeTrue();
        result.IdentityEvidenceIncomplete.Should().BeTrue();
        if (positive)
            result.PathsDiscovered.Should().BeGreaterThan(0);
        else
            result.PathsDiscovered.Should().Be(0);
        coverage.Verify(r => r.ReplaceForEngineAsync(scope, SnapshotId,
            SecurityEvidencePathSearchEngineNames.Privilege,
            It.Is<IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>>(rows =>
                rows.Any(row => row.LimitKind == SecurityEvidencePathSearchLimitKind.IncompleteIdentityEvidence
                    && row.PathsEmitted == result.PathsDiscovered)), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static PrivilegePathEngine CreateEngine(
        AzureInventorySnapshotDetailReadModel snapshot,
        ScopeContext scope,
        InMemorySecurityEvidencePathRepository pathRepository,
        IOperationalSecurityFindingIngestService ingestService,
        ISecurityEvidencePathSearchCoverageRepository? coverage = null)
    {
        return new PrivilegePathEngine(
            CreateSnapshotRepository(snapshot, scope).Object,
            pathRepository,
            ingestService,
            new NoOpSecurityAssetAssertionRepository(),
            NullLogger<PrivilegePathEngine>.Instance,
            coverage ?? new NoOpSecurityEvidencePathSearchCoverageRepository());
    }

    private static Mock<IAzureInventorySnapshotRepository> CreateSnapshotRepository(
        AzureInventorySnapshotDetailReadModel snapshot,
        ScopeContext scope)
    {
        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        snapshotRepository
            .Setup(repository => repository.TryGetSnapshotDetailAsync(scope, SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);
        return snapshotRepository;
    }

    private static OperationalSecurityFindingIngestService CreateIngestService(
        InMemoryOperationalSecurityFindingRepository repository)
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new OperationalSecurityFindingIngestService(
            repository,
            auditService.Object,
            new InMemoryArchLucidUnitOfWorkFactory(),
            NullLogger<OperationalSecurityFindingIngestService>.Instance);
    }

    private static AzureInventorySnapshotDetailReadModel BuildGroupNestedContributorSnapshot(Guid storageRowId)
    {
        string userPrincipalNode = AzureInventoryPrincipalNodeId.Format(UserPrincipalId);
        string groupPrincipalNode = AzureInventoryPrincipalNodeId.Format(GroupPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = StorageAccountArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = Guid.NewGuid(),
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = GroupPrincipalId,
                    Scope = StorageAccountArm,
                    RoleDefinitionId = ContributorRoleDefinitionId,
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = userPrincipalNode,
                    ToAzureResourceId = groupPrincipalNode,
                    RelationshipType = GraphEdgeTypes.MemberOf,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    InferenceSource = GraphEdgeInferenceSources.InventoryEntraGroupMembership,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = groupPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = groupPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };
    }

    private static AzureInventorySnapshotDetailReadModel BuildFederatedContributorSnapshot(
        Guid storageRowId,
        AzureInventoryFederatedCredentialRow credential)
    {
        string principalNode = credential.PrincipalNodeId;

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = StorageAccountArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = Guid.NewGuid(),
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = credential.PrincipalId,
                    Scope = StorageAccountArm,
                    RoleDefinitionId = ContributorRoleDefinitionId,
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = credential.NodeId,
                    ToAzureResourceId = principalNode,
                    RelationshipType = GraphEdgeTypes.FederatesAs,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };
    }

    private static AzureInventorySnapshotDetailReadModel BuildManagedIdentityBlobReaderSnapshot(
        Guid storageRowId,
        Guid managedIdentityRowId)
    {
        string userPrincipalNode = AzureInventoryPrincipalNodeId.Format(UserPrincipalId);
        string managedIdentityPrincipalNode = AzureInventoryPrincipalNodeId.Format(ManagedIdentityPrincipalId);

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = CreateHeader(),
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = storageRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = StorageAccountArm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = Guid.NewGuid(),
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = managedIdentityRowId,
                    SnapshotId = SnapshotId,
                    TenantId = TenantId,
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                },
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = managedIdentityRowId,
                    PropertyKey = "principalId",
                    PropertyValue = ManagedIdentityPrincipalId,
                },
            ],
            RoleAssignments =
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    PrincipalId = ManagedIdentityPrincipalId,
                    Scope = StorageAccountArm,
                    RoleDefinitionId = BlobReaderRoleDefinitionId,
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = userPrincipalNode,
                    ToAzureResourceId = ManagedIdentityArm,
                    RelationshipType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.HasRole,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = managedIdentityPrincipalNode,
                    ToAzureResourceId = StorageAccountArm,
                    RelationshipType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_multiple_write_roles_persist_distinct_findings_and_are_idempotent(bool reverse)
    {
        var original = BuildManagedIdentityBlobReaderSnapshot(Guid.NewGuid(), Guid.NewGuid());
        const string owner = "8e3af657-a8ff-443c-a75c-2fe8c4bcb635";
        var roles = reverse ? new[] { ContributorRoleDefinitionId, owner } : new[] { owner, ContributorRoleDefinitionId };
        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = original.Header, Resources = original.Resources, Properties = original.Properties,
            Relationships = original.Relationships,
            RoleAssignments = roles.Select(role => new AzureInventoryRoleAssignmentReadModel
            { PrincipalId = ManagedIdentityPrincipalId, Scope = StorageAccountArm, RoleDefinitionId = role }).ToList(),
        };
        InMemorySecurityEvidencePathRepository paths = new();
        InMemoryOperationalSecurityFindingRepository findings = new();
        var scope = CreateScope();
        var engine = CreateEngine(snapshot, scope, paths, CreateIngestService(findings));
        var first = await engine.RunAsync(scope, SnapshotId, SecureNowArchitectConstants.SystemActorId);
        Assert.True(first.Succeeded);
        Assert.Equal(6, first.PathsDiscovered);
        Assert.Equal(6, first.PathsPersisted);
        Assert.Equal(6, findings.StoredFindings.Count);
        Assert.Contains(findings.StoredFindings, finding => finding.Title.Contains("(Owner)", StringComparison.Ordinal));
        Assert.Contains(findings.StoredFindings, finding => finding.Title.Contains("(Contributor)", StringComparison.Ordinal));
        var second = await engine.RunAsync(scope, SnapshotId, SecureNowArchitectConstants.SystemActorId);
        Assert.True(second.Succeeded);
        Assert.Equal(0, second.PathsPersisted);
        Assert.Equal(6, paths.StoredPaths.Count);
        Assert.Equal(6, findings.StoredFindings.Count);
    }

    private static AzureInventorySnapshotRecord CreateHeader() =>
        new()
        {
            SnapshotId = SnapshotId,
            TenantId = TenantId,
            SubscriptionId = SubscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
        };

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private sealed class InMemorySecurityEvidencePathRepository : ISecurityEvidencePathRepository
    {
        public List<SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public List<SecurityEvidencePathHopRecord> StoredHops { get; } = [];

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            SecurityEvidencePathRecord? match = StoredPaths.FirstOrDefault(path =>
                path.TenantId == tenantId && path.PathId == pathId);

            return Task.FromResult(match);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default)
        {
            SecurityEvidencePathRecord? match = StoredPaths.FirstOrDefault(path =>
                path.TenantId == tenantId
                && path.SnapshotId == snapshotId
                && path.CanonicalHopHashSha256.SequenceEqual(canonicalHopHashSha256));

            return Task.FromResult(match);
        }

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SecurityEvidencePathHopRecord> hops = StoredHops
                .Where(hop => hop.TenantId == tenantId && hop.PathId == pathId)
                .OrderBy(static hop => hop.HopOrdinal)
                .ToList();

            return Task.FromResult(hops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default)
        {
            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(pathHeader, hops);

            SecurityEvidencePathRecord? existing = StoredPaths.FirstOrDefault(path =>
                path.TenantId == validated.Path.TenantId
                && path.SnapshotId == validated.Path.SnapshotId
                && path.CanonicalHopHashSha256.SequenceEqual(validated.Path.CanonicalHopHashSha256));

            if (existing is not null)
            {
                return Task.FromResult(new SecurityEvidencePathInsertResult
                {
                    PathId = existing.PathId,
                    Created = false,
                });
            }

            StoredPaths.Add(validated.Path);
            StoredHops.AddRange(validated.Hops);

            return Task.FromResult(new SecurityEvidencePathInsertResult
            {
                PathId = validated.Path.PathId,
                Created = true,
            });
        }

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)>((StoredPaths, StoredPaths.Count));

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>(
                StoredPaths
                    .Where(path =>
                        path.TenantId == scope.TenantId
                        && path.WorkspaceId == scope.WorkspaceId
                        && path.ProjectId == scope.ProjectId
                        && path.SnapshotId == scope.SnapshotId)
                    .ToList());
    }

    private sealed class InMemoryOperationalSecurityFindingRepository : IOperationalSecurityFindingRepository
    {
        public List<OperationalSecurityFindingRecord> StoredFindings { get; } = [];

        public List<OperationalSecurityFindingObservationRecord> StoredObservations { get; } = [];

        public List<OperationalSecurityFindingMetadataRecord> StoredMetadata { get; } = [];

        public Task<OperationalSecurityFindingRecord?> TryGetByNaturalKeyAsync(
            Guid tenantId,
            CloudProvider provider,
            string sourceSystem,
            string sourceFindingId,
            CancellationToken cancellationToken = default)
        {
            OperationalSecurityFindingRecord? match = StoredFindings.FirstOrDefault(finding =>
                finding.TenantId == tenantId
                && finding.Provider == provider
                && finding.SourceSystem == sourceSystem
                && finding.SourceFindingId == sourceFindingId);

            return Task.FromResult(match);
        }

        public Task<OperationalSecurityFindingRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default)
        {
            OperationalSecurityFindingRecord? match = StoredFindings.FirstOrDefault(finding =>
                finding.TenantId == tenantId && finding.FindingId == findingId);

            return Task.FromResult(match);
        }

        public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByTenantAsync(
            Guid tenantId,
            OperationalSecurityFindingStatus? status,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingRecord>>(StoredFindings.ToList());

        public Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)>(([], 0));

        public Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingMetadataRecord>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingObservationRecord>> ListObservationsByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingObservationRecord>>([]);

        public Task InsertAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            StoredFindings.Add(finding);
            StoredMetadata.AddRange(metadata);
            StoredObservations.Add(observation);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord? observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            int index = StoredFindings.FindIndex(row => row.FindingId == finding.FindingId);

            if (index >= 0)
            {
                StoredFindings[index] = finding;
            }

            StoredMetadata.AddRange(metadata);

            if (observation is not null)
            {
                StoredObservations.Add(observation);
            }

            return Task.CompletedTask;
        }
    }
}
