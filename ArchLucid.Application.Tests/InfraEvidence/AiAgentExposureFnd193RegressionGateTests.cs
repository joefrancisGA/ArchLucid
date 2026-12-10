using System.Text.Json;

using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Transactions;
using ArchLucid.TestSupport.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
/// FND-193 regression gate for FND-187: ranker-independent synthetic snapshots that pin agent blast-radius semantics.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "FND-193")]
public sealed class AiAgentExposureFnd193RegressionGateTests
{
    private static readonly Guid WorkspaceId = Guid.Parse("e2e2e2e2-e2e2-e2e2-e2e2-e2e2e2e2e2e2");
    private static readonly Guid ProjectId = Guid.Parse("e3e3e3e3-e3e3-e3e3-e3e3-e3e3e3e3e3e3");

    [Fact]
    public async Task Pinned_ai_agent_exposure_oracle_matches_engines_and_matchers()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            string kind = caseRow.GetProperty("fixture").GetProperty("kind").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");

            switch (kind)
            {
                case "privilegeEngineReadReach":
                    await AssertPrivilegeEngineReadReachAsync(expect);
                    break;
                case "privilegeEngineNoRole":
                    AssertPrivilegeEngineNoRole(expect);
                    break;
                case "storageOnlyClassifier":
                    AssertStorageOnlyClassifier(expect);
                    break;
                case "retrievalStoreWriteMatcher":
                    AssertRetrievalStoreWrite(expect, expectedWrite: true);
                    break;
                case "retrievalStoreReadOnlyMatcher":
                    AssertRetrievalStoreWrite(expect, expectedWrite: false);
                    break;
                case "retrievalStoreLinkedBackingWriteMatcher":
                    AssertRetrievalStoreLinkedBackingWrite(expect);
                    break;
                case "retrievalStoreUnlinkedBackingWriteMatcher":
                    AssertRetrievalStoreUnlinkedBackingWrite(expect);
                    break;
                case "privilegeEngineRetrievalWrite":
                    await AssertPrivilegeEngineRetrievalWriteAsync(expect);
                    break;
                case "declaredInfluenceExpired":
                    AssertInfluenceExpired(expect);
                    break;
                case "declaredInfluenceActiveGraphEdge":
                    AssertInfluenceActiveGraphEdge(expect);
                    break;
                case "declaredInfluenceNoAssertionGraph":
                    AssertInfluenceNoAssertionGraph(expect);
                    break;
                case "privilegeEngineDeclaredInfluence":
                    await AssertPrivilegeEngineDeclaredInfluenceAsync(expect);
                    break;
                case "capabilityEngineAiEgress":
                    await AssertCapabilityEngineAiEgressAsync(expect);
                    break;
                case "aiEgressMatcherPrivateSql":
                    AssertAiEgressMatcherPrivateSql(expect);
                    break;
                case "capabilityEngineHonestCopy":
                    await AssertCapabilityHonestCopyAsync(expect);
                    break;
                default:
                    throw new InvalidOperationException($"Unknown FND-193 fixture kind '{kind}' for case '{id}'.");
            }
        }
    }

    private static async Task AssertPrivilegeEngineReadReachAsync(JsonElement expect)
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        PrivilegePathEngine engine = CreatePrivilegeEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        OperationalSecurityFindingRecord[] aiFindings = findingRepository.StoredFindings
            .Where(finding => finding.Title is not null
                && finding.Title.StartsWith("AI agent exposure:", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        aiFindings.Length.Should().BeGreaterThanOrEqualTo(expect.GetProperty("aiExposureFindingCountMin").GetInt32());

        if (expect.GetProperty("requiresPathId").GetBoolean())
        {
            aiFindings.Should().AllSatisfy(finding => finding.PathId.Should().NotBeNull());
        }

        if (expect.GetProperty("requiresAiAgentExposureMetadata").GetBoolean())
        {
            findingRepository.StoredMetadata.Should().Contain(row =>
                aiFindings.Any(finding => finding.FindingId == row.FindingId)
                && row.MetadataKey == SecureNowArchitectConstants.AiAgentExposureMetadataKey
                && row.MetadataValue == "true");
        }
    }

    private static void AssertPrivilegeEngineNoRole(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.AiWorkloadIdentityWithoutRole();
        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates =
            PrivilegePathEnumerator.Enumerate(graph, new PrivilegePathEngineOptions());

        int aiCandidates = candidates.Count(candidate =>
            AiAgentExposurePathMatcher.PrivilegeCandidateOriginatesFromAiWorkload(candidate, snapshot));

        aiCandidates.Should().Be(expect.GetProperty("aiPrivilegeCandidateCount").GetInt32());
    }

    private static void AssertStorageOnlyClassifier(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.StorageAccountOnly();
        AzureAiWorkloadCatalog.List(snapshot).Count.Should().Be(expect.GetProperty("aiWorkloadCount").GetInt32());
    }

    private static void AssertRetrievalStoreWrite(JsonElement expect, bool expectedWrite)
    {
        AzureInventorySnapshotDetailReadModel snapshot = expectedWrite
            ? AiAgentExposureSyntheticSnapshots.SearchWriteViaManagedIdentity()
            : AiAgentExposureSyntheticSnapshots.SearchReadOnlyViaManagedIdentity();

        PrivilegePathCandidate candidate = BuildWriteCandidate(
            expectedWrite ? AiAgentExposureSyntheticSnapshots.SearchArm : AiAgentExposureSyntheticSnapshots.SearchArm,
            expectedWrite);

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot)
            .Should().Be(expect.GetProperty("isRetrievalStoreWritePath").GetBoolean());
    }

    private static void AssertRetrievalStoreLinkedBackingWrite(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.LinkedBackingStorageWriteViaManagedIdentity();

        PrivilegePathCandidate candidate = BuildWriteCandidate(AiAgentExposureSyntheticSnapshots.StorageArm, write: true);

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot)
            .Should().Be(expect.GetProperty("isRetrievalStoreWritePath").GetBoolean());
    }

    private static void AssertRetrievalStoreUnlinkedBackingWrite(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.UnlinkedStorageWriteViaManagedIdentity();

        PrivilegePathCandidate candidate = BuildWriteCandidate(AiAgentExposureSyntheticSnapshots.StorageArm, write: true);

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot)
            .Should().Be(expect.GetProperty("isRetrievalStoreWritePath").GetBoolean());
    }

    private static async Task AssertPrivilegeEngineRetrievalWriteAsync(JsonElement expect)
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.SearchWriteViaManagedIdentity();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        PrivilegePathEngine engine = CreatePrivilegeEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        OperationalSecurityFindingRecord[] retrievalFindings = findingRepository.StoredFindings
            .Where(finding => finding.Title is not null
                && finding.Title.Contains("Retrieval store write exposure", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        retrievalFindings.Length.Should().BeGreaterThanOrEqualTo(
            expect.GetProperty("retrievalWriteFindingCountMin").GetInt32());

        if (expect.GetProperty("requiresRetrievalWriteMetadata").GetBoolean())
        {
            findingRepository.StoredMetadata.Should().Contain(row =>
                retrievalFindings.Any(finding => finding.FindingId == row.FindingId)
                && row.MetadataKey == SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey
                && row.MetadataValue == "true");
        }

        if (expect.GetProperty("requiresIndexAclInsufficientMetadata").GetBoolean())
        {
            findingRepository.StoredMetadata.Should().Contain(row =>
                retrievalFindings.Any(finding => finding.FindingId == row.FindingId)
                && row.MetadataKey == SecureNowArchitectConstants.AiRetrievalStoreIndexAclInsufficientMetadataKey
                && row.MetadataValue == "true");
        }
    }

    private static PrivilegePathCandidate BuildWriteCandidate(string targetArm, bool write) =>
        new()
        {
            Hops =
            [
                new PrivilegePathEdge
                {
                    FromNodeId = AzureInventoryPrincipalNodeId.Format(AiAgentExposureSyntheticSnapshots.ManagedIdentityPrincipalId),
                    ToNodeId = targetArm,
                    EdgeType = write ? GraphEdgeTypes.CanWrite : GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
        };

    private static void AssertInfluenceExpired(JsonElement expect)
    {
        Guid workloadCloudId = Guid.NewGuid();
        DateTime utcNow = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
                TenantId = AiAgentExposureSyntheticSnapshots.PinnedTenantId,
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    AzureResourceId = AiAgentExposureSyntheticSnapshots.CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = workloadCloudId,
                },
            ],
        };

        List<SecurityAssetAssertionRecord> assertions =
        [
            new()
            {
                AssertionId = Guid.NewGuid(),
                CloudResourceId = workloadCloudId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(-1),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("expired-corpus"),
            },
        ];

        AiDeclaredInfluenceCatalog.ListActive(snapshot, assertions, utcNow).Count
            .Should().Be(expect.GetProperty("activeInfluenceBindingCount").GetInt32());
    }

    private static void AssertInfluenceActiveGraphEdge(JsonElement expect)
    {
        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();

        List<SecurityAssetAssertionRecord> assertions =
        [
            new()
            {
                AssertionId = Guid.NewGuid(),
                CloudResourceId = AiAgentExposureSyntheticSnapshots.PinnedAiWorkloadCloudResourceId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(30),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("public-web-corpus"),
            },
        ];

        InventoryPrivilegePathGraphSnapshot graph =
            InventoryPrivilegePathGraph.Build(snapshot, null, assertions, utcNow);

        graph.DeclaredInfluenceBindings.Should().HaveCount(1);
        AiDeclaredInfluenceExposureMatcher.GraphContainsInfluencedByEdge(graph.OutgoingEdges)
            .Should().Be(expect.GetProperty("graphContainsInfluencedBy").GetBoolean());
    }

    private static void AssertInfluenceNoAssertionGraph(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);

        AiDeclaredInfluenceExposureMatcher.GraphContainsInfluencedByEdge(graph.OutgoingEdges)
            .Should().Be(expect.GetProperty("graphContainsInfluencedBy").GetBoolean());
    }

    private static async Task AssertPrivilegeEngineDeclaredInfluenceAsync(JsonElement expect)
    {
        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();

        InMemorySecurityAssetAssertionRepository assertionRepository = new();
        assertionRepository.Add(
            new SecurityAssetAssertionRecord
            {
                AssertionId = Guid.NewGuid(),
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CloudResourceId = AiAgentExposureSyntheticSnapshots.PinnedAiWorkloadCloudResourceId,
                Status = SecurityAssetAssertionStatus.Active,
                ExpirationUtc = utcNow.AddDays(30),
                EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("public-web-corpus"),
            });

        List<SecurityEvidencePathWithHops> persistedPaths = [];
        PrivilegePathEngine engine = CreatePrivilegeEngine(
            snapshot,
            scope,
            findingRepository,
            assertionRepository,
            persistedPaths);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        OperationalSecurityFindingRecord[] influenceFindings = findingRepository.StoredFindings
            .Where(finding => finding.Title is not null
                && finding.Title.Contains("Declared influence exposure", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        influenceFindings.Length.Should().BeGreaterThanOrEqualTo(
            expect.GetProperty("declaredInfluenceFindingCountMin").GetInt32());

        if (expect.GetProperty("requiresDeclaredInfluenceMetadata").GetBoolean())
        {
            findingRepository.StoredMetadata.Should().Contain(row =>
                influenceFindings.Any(finding => finding.FindingId == row.FindingId)
                && row.MetadataKey == SecureNowArchitectConstants.AiDeclaredInfluenceExposureMetadataKey
                && row.MetadataValue == "true");
        }

        if (expect.TryGetProperty("requiresPersistedInfluencedByHop", out JsonElement hopExpect)
            && hopExpect.GetBoolean())
        {
            persistedPaths.Should().NotBeEmpty();
            SecurityEvidencePathWithHops taggedPathWrite = persistedPaths.First(pathWrite =>
                pathWrite.Hops.Any(hop =>
                    string.Equals(hop.EdgeType, GraphEdgeTypes.InfluencedBy, StringComparison.OrdinalIgnoreCase)));
            OperationalSecurityFindingRecord taggedFinding = influenceFindings
                .Single(finding => finding.PathId == taggedPathWrite.Path.PathId);
            string? hopCountMetadata = findingRepository.StoredMetadata
                .FirstOrDefault(row =>
                    row.FindingId == taggedFinding.FindingId && row.MetadataKey == "hopCount")
                ?.MetadataValue;

            hopCountMetadata.Should().Be(taggedPathWrite.Hops.Count.ToString());
        }
    }

    private static async Task AssertCapabilityEngineAiEgressAsync(JsonElement expect)
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.AiWorkloadSearchReadWithUnrestrictedEgress();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        CapabilityToFlowEngine engine = CreateCapabilityEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        OperationalSecurityFindingRecord[] egressFindings = findingRepository.StoredFindings
            .Where(finding => finding.Title is not null
                && finding.Title.Contains("AI egress exposure", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        egressFindings.Length.Should().BeGreaterThanOrEqualTo(expect.GetProperty("aiEgressFindingCountMin").GetInt32());

        if (expect.GetProperty("requiresAiEgressMetadata").GetBoolean())
        {
            findingRepository.StoredMetadata.Should().Contain(row =>
                egressFindings.Any(finding => finding.FindingId == row.FindingId)
                && row.MetadataKey == SecureNowArchitectConstants.AiEgressExposureMetadataKey
                && row.MetadataValue == "true");
        }

        string description = egressFindings[0].Description ?? string.Empty;

        foreach (JsonElement required in expect.GetProperty("descriptionMustContain").EnumerateArray())
        {
            description.ToLowerInvariant().Should().Contain(required.GetString()!.ToLowerInvariant());
        }
    }

    private static void AssertAiEgressMatcherPrivateSql(JsonElement expect)
    {
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        CapabilityToFlowCandidate candidate = CapabilityToFlowEnumerator
            .Enumerate(snapshot, new PrivilegePathEngineOptions())
            .Should()
            .ContainSingle()
            .Subject;

        AiEgressCapabilityToFlowMatcher.ShouldTagOperationalFinding(candidate, snapshot)
            .Should().Be(expect.GetProperty("shouldTagAiEgress").GetBoolean());
    }

    private static async Task AssertCapabilityHonestCopyAsync(JsonElement expect)
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        CapabilityToFlowEngine engine = CreateCapabilityEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        findingRepository.StoredFindings.Should().NotBeEmpty();

        foreach (OperationalSecurityFindingRecord finding in findingRepository.StoredFindings)
        {
            if (expect.GetProperty("findingTitleHonest").GetBoolean())
            {
                CapabilityToFlowCopyGuard.IsHonestCopy(finding.Title).Should().BeTrue();
            }

            string description = finding.Description ?? string.Empty;

            foreach (JsonElement forbidden in expect.GetProperty("descriptionMustNotContain").EnumerateArray())
            {
                description.ToLowerInvariant().Should().NotContain(forbidden.GetString()!.ToLowerInvariant());
            }
        }
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = AiAgentExposureSyntheticSnapshots.PinnedTenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static PrivilegePathEngine CreatePrivilegeEngine(
        AzureInventorySnapshotDetailReadModel snapshot,
        ScopeContext scope,
        InMemoryOperationalSecurityFindingRepository findingRepository,
        ISecurityAssetAssertionRepository? assertionRepository = null,
        List<SecurityEvidencePathWithHops>? persistedPathCapture = null)
    {
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repository => repository.TryGetSnapshotDetailAsync(
                scope,
                AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        return new PrivilegePathEngine(
            snapshots.Object,
            CreatePathRepositoryMock(persistedPathCapture),
            CreateIngestService(findingRepository),
            assertionRepository ?? new NoOpSecurityAssetAssertionRepository(),
            NullLogger<PrivilegePathEngine>.Instance,
            new NoOpSecurityEvidencePathSearchCoverageRepository());
    }

    private sealed class InMemorySecurityAssetAssertionRepository : ISecurityAssetAssertionRepository
    {
        private readonly List<SecurityAssetAssertionRecord> _rows = [];

        public void Add(SecurityAssetAssertionRecord record) => _rows.Add(record);

        public Task InsertAsync(
            SecurityAssetAssertionRecord record,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null) =>
            throw new NotSupportedException();

        public Task<SecurityAssetAssertionRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid assertionId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityAssetAssertionRecord?>(
                _rows.FirstOrDefault(row => row.TenantId == tenantId && row.AssertionId == assertionId));

        public Task<IReadOnlyList<SecurityAssetAssertionRecord>> ListByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityAssetAssertionRecord>>(
                _rows.Where(row => row.TenantId == tenantId).ToList());

        public Task<SecurityAssetAssertionRecord?> TryGetActiveByCloudResourceIdAsync(
            Guid tenantId,
            Guid cloudResourceId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Guid>> ListActiveAssertionIdsAsync(
            Guid tenantId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityAssetAssertionRecord>> MarkExpiredAsync(
            Guid tenantId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task MarkExpiryProcessedAsync(
            Guid tenantId,
            Guid assertionId,
            DateTime processedUtc,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task RevokeAsync(
            Guid tenantId,
            Guid assertionId,
            string revokedByActorKey,
            DateTime revokedUtc,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UpdateRenewalAsync(
            SecurityAssetAssertionRecord record,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private static CapabilityToFlowEngine CreateCapabilityEngine(
        AzureInventorySnapshotDetailReadModel snapshot,
        ScopeContext scope,
        InMemoryOperationalSecurityFindingRepository findingRepository)
    {
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repository => repository.TryGetSnapshotDetailAsync(
                scope,
                AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        return new CapabilityToFlowEngine(
            snapshots.Object,
            CreatePathRepositoryMock(),
            CreateIngestService(findingRepository),
            NullLogger<CapabilityToFlowEngine>.Instance);
    }

    private static ISecurityEvidencePathRepository CreatePathRepositoryMock(
        List<SecurityEvidencePathWithHops>? persistedPathCapture = null)
    {
        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(repository => repository.InsertBatchIfNotExistsAsync(
                It.IsAny<IReadOnlyList<SecurityEvidencePathWithHops>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SecurityEvidencePathWithHops> writes, CancellationToken _) =>
            {
                if (persistedPathCapture is not null)
                {
                    persistedPathCapture.AddRange(writes);
                }

                return (IReadOnlyList<SecurityEvidencePathInsertResult>)writes.Select(write => new SecurityEvidencePathInsertResult
                {
                    PathId = write.Path.PathId != Guid.Empty ? write.Path.PathId : Guid.NewGuid(),
                    Created = true,
                }).ToList();
            });

        paths.Setup(repository => repository.InsertIfNotExistsAsync(
                It.IsAny<SecurityEvidencePathRecord>(),
                It.IsAny<IReadOnlyList<SecurityEvidencePathHopRecord>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityEvidencePathRecord path, IReadOnlyList<SecurityEvidencePathHopRecord> _, CancellationToken _) =>
                new SecurityEvidencePathInsertResult
                {
                    PathId = path.PathId != Guid.Empty ? path.PathId : Guid.NewGuid(),
                    Created = true,
                });

        return paths.Object;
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
            OperationalSecurityFindingIngestTestFactory.EmptyPathRepository(),
            ArchLucid.TestSupport.InfraEvidence.SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            auditService.Object,
            new InMemoryArchLucidUnitOfWorkFactory(),
            NullLogger<OperationalSecurityFindingIngestService>.Instance);
    }

    private sealed class InMemoryOperationalSecurityFindingRepository : IOperationalSecurityFindingRepository
    {
        public List<OperationalSecurityFindingRecord> StoredFindings { get; } = [];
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
            CancellationToken cancellationToken = default) =>
            Task.FromResult<OperationalSecurityFindingRecord?>(null);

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
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord? observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null) =>
            Task.CompletedTask;
    }

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd193", "ai-agent-exposure-regression-cases.json");

            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("FND-193 ai-agent-exposure regression oracle fixture is absent.");
    }
}