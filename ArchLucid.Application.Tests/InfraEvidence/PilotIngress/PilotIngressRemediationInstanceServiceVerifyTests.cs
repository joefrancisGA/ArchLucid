using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;
using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

/// <summary>FND-200/202: VerifyAsync publishes persisted pilot evidence and closure decisions.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "202")]
public sealed class PilotIngressRemediationInstanceServiceVerifyTests
{
    private static readonly Guid TenantId = Guid.Parse("12121212-1212-1212-1212-121212121212");
    private static readonly Guid WorkspaceId = Guid.Parse("23232323-2323-2323-2323-232323232323");
    private static readonly Guid ProjectId = Guid.Parse("34343434-3434-3434-3434-343434343434");
    private static readonly Guid PatternId = Guid.Parse("01010101-0101-0101-0101-010101010101");
    private static readonly Guid VersionId = Guid.Parse("02020202-0202-0202-0202-020202020202");
    private static readonly Guid InstanceId = Guid.Parse("45454545-4545-4545-4545-454545454545");
    private static readonly Guid FindingId = Guid.Parse("56565656-5656-5656-5656-565656565656");
    private static readonly Guid PathId = Guid.Parse("67676767-6767-6767-6767-676767676767");
    private static readonly Guid CloudResourceId = Guid.Parse("78787878-7878-7878-7878-787878787878");
    private static readonly Guid ExecutionSnapshotId = Guid.Parse("89898989-8989-8989-8989-898989898989");
    private static readonly Guid VerificationSnapshotId = Guid.Parse("90909090-9090-9090-9090-909090909090");
    private static readonly byte[] CanonicalHash = Enumerable.Repeat((byte)0xAB, 32).ToArray();
    private static readonly string CanonicalHashHex = Convert.ToHexStringLower(CanonicalHash);
    private static readonly DateTime ExecutionCapturedUtc = new(2026, 12, 10, 18, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ChangeImplementedUtc = new(2026, 12, 10, 18, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime VerificationCapturedUtc = new(2026, 12, 10, 19, 0, 0, DateTimeKind.Utc);
    private static readonly string AdvisoryArtifactSha256 = new('c', 64);
    private static readonly DateTime AdvisoryObservedUtc = ChangeImplementedUtc.AddMinutes(-30);

    [Fact]
    public async Task VerifyAsync_persists_path_analysis_evidence_and_closure_decision_even_when_verification_fails()
    {
        PilotIngressVerifyHarness harness = await BuildHarnessAsync(verificationPaths: []);
        Mock<IOperationalSecurityFindingRepository> findingRepository = harness.FindingRepository;

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            harness.Scope,
            InstanceId,
            VerificationSnapshotId,
            "verifier");

        result.Succeeded.Should().BeFalse("trusted path completion is absent in this fixture");

        RemediationInstanceRecord persisted = harness.InstanceRepository.Instances.Single();
        persisted.Status.Should().Be(RemediationInstanceStatus.VerificationFailed);
        persisted.VerificationResultJson.Should().NotBeNullOrWhiteSpace();

        using JsonDocument document = JsonDocument.Parse(persisted.VerificationResultJson!);
        document.RootElement.TryGetProperty("pathAnalysisEvidence", out JsonElement evidence).Should().BeTrue();
        document.RootElement.TryGetProperty("pilotTicketClosureDecision", out JsonElement decision).Should().BeTrue();
        decision.GetProperty("automaticClosureAllowed").GetBoolean().Should().BeFalse();

        findingRepository.Verify(
            repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task VerifyAsync_allows_automatic_closure_and_closes_advisory_when_trusted_path_is_blocked()
    {
        PilotIngressVerifyHarness harness = await BuildHarnessAsync(
            verificationPaths: [],
            trustedSecureNowCoverage: true,
            includeAdvisory: true);

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            harness.Scope,
            InstanceId,
            VerificationSnapshotId,
            "verifier");

        result.Succeeded.Should().BeTrue();
        RemediationInstanceRecord persisted = harness.InstanceRepository.Instances.Single();
        persisted.Status.Should().Be(RemediationInstanceStatus.Verified);
        persisted.VerificationResultJson.Should().NotBeNullOrWhiteSpace();

        using JsonDocument document = JsonDocument.Parse(persisted.VerificationResultJson!);
        document.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("automaticClosureAllowed").GetBoolean()
            .Should().BeTrue();
        document.RootElement.GetProperty("pathAnalysisEvidence").GetProperty("result").GetInt32()
            .Should().Be((int)PathAnalysisResultV1.Blocked);

        harness.FindingRepository.Verify(
            repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<OperationalSecurityFindingRecord>(),
                InstanceId,
                VerificationSnapshotId,
                VerificationCapturedUtc,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task VerifyAsync_denies_automatic_closure_when_original_path_hash_still_on_verification_snapshot()
    {
        SecurityEvidencePathRecord stillPresentPath = new()
        {
            PathId = Guid.NewGuid(),
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = VerificationSnapshotId,
            PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = PathConfidenceBand.HighlyLikely,
            CanonicalHopHashSha256 = CanonicalHash,
            WeakestHopOrdinal = 0,
            WeakestHopReason = "still public",
            CreatedUtc = VerificationCapturedUtc,
            UpdatedUtc = VerificationCapturedUtc,
        };

        PilotIngressVerifyHarness harness = await BuildHarnessAsync(
            verificationPaths: [stillPresentPath],
            trustedSecureNowCoverage: true,
            includeAdvisory: true);

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            harness.Scope,
            InstanceId,
            VerificationSnapshotId,
            "verifier");

        result.Succeeded.Should().BeFalse();

        using JsonDocument document = JsonDocument.Parse(
            harness.InstanceRepository.Instances.Single().VerificationResultJson!);
        document.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("automaticClosureAllowed").GetBoolean()
            .Should().BeFalse();

        harness.FindingRepository.Verify(
            repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task VerifyAsync_pilot_decision_is_deterministic_for_identical_inputs()
    {
        string jsonA = await RunVerifyAndReadJsonAsync(await BuildHarnessAsync(verificationPaths: []));
        string jsonB = await RunVerifyAndReadJsonAsync(await BuildHarnessAsync(verificationPaths: []));

        using JsonDocument a = JsonDocument.Parse(jsonA);
        using JsonDocument b = JsonDocument.Parse(jsonB);
        a.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("denialCode").GetString()
            .Should().Be(b.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("denialCode").GetString());
        a.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("automaticClosureAllowed").GetBoolean()
            .Should().Be(b.RootElement.GetProperty("pilotTicketClosureDecision").GetProperty("automaticClosureAllowed").GetBoolean());
    }

    private static async Task<string> RunVerifyAndReadJsonAsync(PilotIngressVerifyHarness harness)
    {
        await harness.Service.VerifyAsync(harness.Scope, InstanceId, VerificationSnapshotId, "verifier");
        return harness.InstanceRepository.Instances.Single().VerificationResultJson!;
    }

    private static async Task<PilotIngressVerifyHarness> BuildHarnessAsync(
        IReadOnlyList<SecurityEvidencePathRecord> verificationPaths,
        bool trustedSecureNowCoverage = false,
        bool includeAdvisory = false)
    {
        RemediationPathNarrative narrative = new()
        {
            PathId = PathId,
            CanonicalHopHashHex = CanonicalHashHex,
            VerificationQueries =
            [
                $"path:hash-absent={CanonicalHashHex}",
                "property:enablePublicNetworkAccess=false",
            ],
        };

        PilotIngressInMemoryRemediationInstanceRepository instanceRepository = new();
        instanceRepository.Instances.Add(new RemediationInstanceRecord
        {
            InstanceId = InstanceId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            FindingId = FindingId,
            PatternId = PatternId,
            PatternVersionId = VersionId,
            PatternKey = "pilot.ingress.lb",
            FrozenPatternVersion = "1.0.0",
            AutomationLevel = RemediationAutomationLevel.Guided,
            Status = RemediationInstanceStatus.ChangeImplemented,
            CloudResourceId = CloudResourceId,
            PathId = PathId,
            PathNarrativeJson = RemediationPathNarrativeJson.Serialize(narrative),
            ExecutionSnapshotId = ExecutionSnapshotId,
            ChangeImplementedUtc = ChangeImplementedUtc,
            CreatedByActorKey = "author",
            CreatedUtc = ChangeImplementedUtc.AddHours(-2),
            UpdatedUtc = ChangeImplementedUtc,
        });

        PilotIngressInMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(new RemediationPatternVersionRecord
        {
            VersionId = VersionId,
            PatternId = PatternId,
            TenantId = TenantId,
            Version = "1.0.0",
            Status = RemediationPatternStatus.Approved,
            ControlObjective = "Block public ingress",
            ContentJson = JsonSerializer.Serialize(new RemediationPatternVersionContent
            {
                ControlObjective = "Block public ingress",
                Execution = new RemediationPatternExecutionDefinition
                {
                    VerificationQueries =
                    [
                        "snapshot.resource.present",
                        "property:enablePublicNetworkAccess=false",
                        $"property:{AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty}={AdvisoryArtifactSha256}",
                    ],
                },
                Rollback = new RemediationPatternRollbackDefinition { RunbookRef = "rb-ingress" },
            }),
            AutomationLevel = RemediationAutomationLevel.Guided,
            AuthorActorKey = "author",
            ApprovedByActorKey = "approver",
            ApprovedUtc = ChangeImplementedUtc.AddDays(-1),
            CreatedUtc = ChangeImplementedUtc.AddDays(-1),
            UpdatedUtc = ChangeImplementedUtc.AddDays(-1),
        });

        Guid resourceRowId = Guid.NewGuid();
        PilotIngressInMemorySnapshotRepository snapshotRepository = new();
        snapshotRepository.Snapshots[ExecutionSnapshotId] = CreateSnapshot(
            ExecutionSnapshotId, resourceRowId, ExecutionCapturedUtc, completeInventoryCapture: trustedSecureNowCoverage);
        snapshotRepository.Snapshots[VerificationSnapshotId] = CreateSnapshot(
            VerificationSnapshotId,
            resourceRowId,
            VerificationCapturedUtc,
            includeDisabledPublicAccess: true,
            includeObservedAdvisoryArtifact: includeAdvisory,
            completeInventoryCapture: trustedSecureNowCoverage);

        SecurityEvidencePathRecord pathHeader = new()
        {
            PathId = PathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = ExecutionSnapshotId,
            PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = PathConfidenceBand.HighlyLikely,
            CanonicalHopHashSha256 = CanonicalHash,
            WeakestHopOrdinal = 0,
            WeakestHopReason = "public ingress",
            CreatedUtc = ExecutionCapturedUtc,
            UpdatedUtc = ExecutionCapturedUtc,
        };

        Mock<ISecurityEvidencePathRepository> pathRepository = new();
        pathRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(It.IsAny<ProjectScopeKey>(), PathId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pathHeader);
        pathRepository
            .Setup(repository => repository.ListHopsByPathInScopeAsync(It.IsAny<ProjectScopeKey>(), PathId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, Guid _, CancellationToken _) =>
            [
                new SecurityEvidencePathHopRecord
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 0,
                    FromNodeId = SecureNowArchitectConstants.InternetPublicExposureNodeId,
                    ToNodeId = "/loadBalancers/lb1",
                    EdgeType = SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.HighlyLikely,
                    EvidenceReference = "frontend:443",
                    CloudResourceId = Guid.NewGuid(),
                },
            ]);
        pathRepository
            .Setup(repository => repository.ListBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationPaths);

        Mock<IOperationalSecurityFindingRepository> findingRepository = new();
        byte[] findingPayloadHash = Enumerable.Repeat((byte)1, 32).ToArray();
        OperationalSecurityFindingRecord finding = new()
        {
            FindingId = FindingId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            CloudResourceId = CloudResourceId,
            Status = OperationalSecurityFindingStatus.Open,
            PayloadHashSha256 = findingPayloadHash,
            LastObservedUtc = AdvisoryObservedUtc,
        };

        findingRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(It.IsAny<ProjectScopeKey>(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(finding);
        findingRepository
            .Setup(repository => repository.ListMetadataByFindingInScopeAsync(It.IsAny<ProjectScopeKey>(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(includeAdvisory
                ?
                [
                    new OperationalSecurityFindingMetadataRecord
                    {
                        MetadataKey = AdvisoryRemediationEvidence.MetadataKey,
                        MetadataValue = JsonSerializer.Serialize(new AdvisoryRemediationEvidence
                        {
                            AdvisoryId = "advisory-ingress",
                            SourceUrl = "https://example.invalid/advisories/ingress",
                            Owner = AdvisoryRemediationOwner.Customer,
                            ProviderFix = AdvisoryProviderFix.Unknown,
                            CustomerAction = AdvisoryCustomerAction.Required,
                            FixedDeploymentArtifactSha256 = AdvisoryArtifactSha256,
                        }),
                    },
                ]
                : []);

        if (includeAdvisory)
        {
            findingRepository
                .Setup(repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                    It.IsAny<ProjectScopeKey>(),
                    finding,
                    InstanceId,
                    VerificationSnapshotId,
                    VerificationCapturedUtc,
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
        }

        SecureNowCoverageReceiptReader coverageReader = trustedSecureNowCoverage
            ? await PilotIngressTrustedSecureNowCoverageBuilder.BuildForSnapshotAsync(
                new ScopeContext { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectId },
                snapshotRepository.Snapshots[VerificationSnapshotId])
            : new SecureNowCoverageReceiptReader();

        RemediationInstanceService service = new(
            new ProjectScopedRemediationInstanceRepositoryAdapter(instanceRepository),
            Mock.Of<IRemediationPatternMatchRepository>(),
            patternRepository,
            Mock.Of<IOperationalSecurityExceptionRepository>(),
            snapshotRepository,
            Mock.Of<IAdvisoryTerraformRepresentationService>(),
            Mock.Of<IAuditService>(),
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(findingRepository.Object),
            Mock.Of<IRemediationPathNarrativeBuilder>(),
            pathRepository.Object,
            Mock.Of<IAuditManualEvidenceRepository>(),
            Mock.Of<IAuthorityQueryService>(),
            Mock.Of<IManifestHashService>(),
            Mock.Of<IVerifiedRemediationControlAssociationRepository>(),
            pilotIngressCoverageReceiptReader: coverageReader);

        return new PilotIngressVerifyHarness
        {
            Scope = new ScopeContext { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectId },
            InstanceRepository = instanceRepository,
            FindingRepository = findingRepository,
            Service = service,
        };
    }

    private static AzureInventorySnapshotDetailReadModel CreateSnapshot(
        Guid snapshotId,
        Guid resourceRowId,
        DateTime capturedUtc,
        bool includeDisabledPublicAccess = false,
        bool includeObservedAdvisoryArtifact = false,
        bool completeInventoryCapture = false)
    {
        List<AzureInventoryResourcePropertyReadModel> properties = [];

        if (includeDisabledPublicAccess)
        {
            properties.Add(new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = resourceRowId,
                PropertyKey = "enablePublicNetworkAccess",
                PropertyValue = "false",
            });
        }

        if (includeObservedAdvisoryArtifact)
        {
            properties.Add(new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = resourceRowId,
                PropertyKey = AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty,
                PropertyValue = AdvisoryArtifactSha256,
            });
        }

        byte[] contentHash = Enumerable.Repeat((byte)0xCD, 32).ToArray();

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                PackageId = Guid.NewGuid(),
                SubscriptionId = "sub",
                CapturedUtc = capturedUtc,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                CaptureMethod = completeInventoryCapture
                    ? AzureInventoryCaptureMethod.HostedReader
                    : AzureInventoryCaptureMethod.Unknown,
                CaptureVersion = completeInventoryCapture ? "capture-v1" : null,
                CollectorVersion = completeInventoryCapture ? "collector-v1" : null,
                ResourceCount = completeInventoryCapture ? 1 : 0,
                RelationshipCount = 0,
                ErrorCount = 0,
                WarningCount = 0,
                CompletenessScore = completeInventoryCapture ? 1m : 0m,
                ContentHashSha256 = completeInventoryCapture ? contentHash : [],
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = resourceRowId,
                    SnapshotId = snapshotId,
                    TenantId = TenantId,
                    CloudResourceId = CloudResourceId,
                    AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb1",
                    ResourceType = "Microsoft.Network/loadBalancers",
                    SubscriptionId = "sub",
                },
            ],
            Properties = properties,
            Tags = [],
            Relationships = [],
            RoleAssignments = [],
            Diagnostics = [],
        };
    }

    private sealed class PilotIngressVerifyHarness
    {
        public required ScopeContext Scope
        {
            get;
            init;
        }

        public required PilotIngressInMemoryRemediationInstanceRepository InstanceRepository
        {
            get;
            init;
        }

        public required Mock<IOperationalSecurityFindingRepository> FindingRepository
        {
            get;
            init;
        }

        public required RemediationInstanceService Service
        {
            get;
            init;
        }
    }
}