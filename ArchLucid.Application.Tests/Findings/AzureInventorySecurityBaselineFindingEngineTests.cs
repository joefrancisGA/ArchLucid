using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Compliance.Loaders;
using ArchLucid.Decisioning.Compliance.Models;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Services.Findings;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class AzureInventorySecurityBaselineFindingEngineTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task AnalyzeAsync_emits_security_baseline_finding_from_resources_json()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/publicsa",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        (AzureInventorySecurityBaselineFindingEngine sut, FindingAnalysisContext context) =
            CreateSut(CreatePackage(resourcesJson));

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().ContainSingle();
        findings[0].FindingType.Should().Be("AzureInventorySecurityBaseline");
        findings[0].EngineType.Should().Be("azure-inventory-security-baseline");
        findings[0].Category.Should().Be("Security");
        findings[0].Payload.Should().BeOfType<RequirementFindingPayload>();
    }

    [Fact]
    public async Task AnalyzeAsync_links_related_topology_node_when_resource_id_matches_graph()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/publicsa";

        const string resourcesJson =
            $$"""
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "{{resourceId}}",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "topology-storage-1",
                    NodeType = GraphNodeTypes.TopologyResource,
                    Label = "publicsa",
                    Properties = new Dictionary<string, string> { ["resourceId"] = resourceId },
                },
            ],
        };

        (AzureInventorySecurityBaselineFindingEngine sut, FindingAnalysisContext context) =
            CreateSut(CreatePackage(resourcesJson));

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, context, CancellationToken.None);

        findings.Should().ContainSingle();
        findings[0].RelatedNodeIds.Should().ContainSingle().Which.Should().Be("topology-storage-1");
    }

    [Fact]
    public async Task AnalyzeAsync_throws_ConflictException_when_no_evidence_pin()
    {
        (AzureInventorySecurityBaselineFindingEngine sut, FindingAnalysisContext? context) = CreateSutWithoutPin();

        Func<Task> act = () => sut.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task AnalyzeAsync_suppresses_public_access_when_soc2_001_only()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/publicsa",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        (AzureInventorySecurityBaselineFindingEngine sut, FindingAnalysisContext context) =
            CreateSut(CreatePackage(resourcesJson), CreatePack("soc2-001"));

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_public_access_with_cis_az_006()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/publicsa",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        (AzureInventorySecurityBaselineFindingEngine sut, FindingAnalysisContext context) =
            CreateSut(CreatePackage(resourcesJson), CreatePack("cis-az-006"));

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.PolicyRuleId.Should().Be("cis-az-006");
        finding.Trace.RulesApplied.Should().Contain("data-protection");
    }

    [Theory]
    [InlineData("false", "sec-base-036", true)]
    [InlineData("null", "sec-base-036", true)]
    [InlineData("true", "sec-base-036", false)]
    [InlineData("false", "sec-base-006", false)]
    public async Task AnalyzeAsync_event_grid_respects_dedicated_policy_and_evidence(
        string value, string ruleId, bool expectedFinding)
    {
        string json = "[{\"resourceType\":\"Microsoft.EventGrid/topics\","
            + "\"resourceId\":\"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.EventGrid/topics/topic1\","
            + "\"properties\":{\"disableLocalAuth\":" + value + "}}]";
        var (sut, context) = CreateSut(CreatePackage(json), CreatePack(ruleId));
        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        if (!expectedFinding)
        {
            findings.Should().BeEmpty();
            return;
        }

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.PolicyRuleId.Should().Be("sec-base-036");
        var payload = finding.Payload.Should().BeOfType<RequirementFindingPayload>().Subject;
        payload.RequirementText.Should().Contain(value == "null" ? "Insufficient evidence" : "local authentication is enabled");
    }

    [Fact]
    public async Task AnalyzeAsync_event_grid_disabled_local_auth_without_subscription_evidence_records_partial_coverage()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.EventGrid/topics/topic1";
        string resourcesJson =
            "[{\"resourceType\":\"Microsoft.EventGrid/topics\",\"resourceId\":\"" + resourceId
            + "\",\"properties\":{\"disableLocalAuth\":true}}]";
        var package = CreatePackage(resourcesJson);
        var engineType = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, engineType.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("sec-base-036"), registry);
        FindingAnalysisContext context = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
        context.HeldCheckLedger!.HasResourceCoverageGap.Should().BeTrue();
        ResourceAnalysisCoverageDetail? coverage = context.HeldCheckLedger.ResourceCoverage;
        coverage.Should().NotBeNull();
        coverage!.State.Should().Be("incomplete");
        coverage.Rows.Should().Contain(row =>
            row.ResourceId.Equals(resourceId, StringComparison.OrdinalIgnoreCase)
            && row.Dimension == "event-grid-local-authentication"
            && row.State == "partial");
    }

    [Fact]
    public async Task AnalyzeAsync_machine_learning_workspace_without_properties_bag_records_partial_coverage()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1";
        string resourcesJson =
            "[{\"resourceType\":\"Microsoft.MachineLearningServices/workspaces\",\"resourceId\":\"" + resourceId + "\"}]";
        var package = CreatePackage(resourcesJson);
        var engineType = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, engineType.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("cis-az-018"), registry);
        FindingAnalysisContext context = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Payload.Should().BeOfType<RequirementFindingPayload>()
            .Which.RequirementText.Should().Contain("Insufficient evidence");
        context.HeldCheckLedger!.HasResourceCoverageGap.Should().BeTrue();
        ResourceAnalysisCoverageDetail? coverage = context.HeldCheckLedger.ResourceCoverage;
        coverage.Should().NotBeNull();
        coverage!.Rows.Should().Contain(row =>
            row.ResourceId.Equals(resourceId, StringComparison.OrdinalIgnoreCase)
            && row.Dimension == "network-isolation"
            && row.State == "partial");
    }

    [Fact]
    public async Task AnalyzeAsync_machine_learning_workspace_isolated_with_identity_allows_evaluated_without_findings()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1";
        string resourcesJson =
            "[{\"resourceType\":\"Microsoft.MachineLearningServices/workspaces\",\"resourceId\":\"" + resourceId
            + "\",\"properties\":{\"publicNetworkAccess\":false,\"managedNetwork\":{\"isolationMode\":\"AllowOnlyApprovedOutbound\"},"
            + "\"identity\":{\"type\":\"SystemAssigned\"}}}]";
        var package = CreatePackage(resourcesJson);
        var engineType = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, engineType.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("cis-az-018"), registry);
        FindingAnalysisContext context = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
        context.HeldCheckLedger!.HasResourceCoverageGap.Should().BeFalse();
        ResourceAnalysisCoverageDetail? coverage = context.HeldCheckLedger.ResourceCoverage;
        coverage.Should().NotBeNull();
        coverage!.State.Should().Be("complete");
        coverage.Rows.Should().ContainSingle(row =>
            row.State == "evaluated_without_findings"
            && row.Dimension == "network-isolation");
    }

    [Fact]
    public async Task AnalyzeAsync_machine_learning_workspace_public_network_emits_finding_and_complete_coverage()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1";
        string resourcesJson =
            "[{\"resourceType\":\"Microsoft.MachineLearningServices/workspaces\",\"resourceId\":\"" + resourceId
            + "\",\"properties\":{\"publicNetworkAccess\":true}}]";
        var package = CreatePackage(resourcesJson);
        var engineType = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, engineType.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("cis-az-018"), registry);
        FindingAnalysisContext context = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.PolicyRuleId.Should().Be("cis-az-018");
        finding.Trace.RulesApplied.Should().Contain("network-isolation");
        context.HeldCheckLedger!.HasResourceCoverageGap.Should().BeFalse();
        context.HeldCheckLedger.ResourceCoverage!.Rows.Should().Contain(row =>
            row.Dimension == "network-isolation" && row.State == "evaluated_with_findings");
    }

    [Fact]
    public async Task AnalyzeAsync_event_grid_with_successful_subscription_companion_allows_evaluated_without_findings()
    {
        const string resourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.EventGrid/topics/topic1";
        string resourcesJson =
            "[{\"resourceType\":\"Microsoft.EventGrid/topics\",\"resourceId\":\"" + resourceId
            + "\",\"properties\":{\"disableLocalAuth\":true}}]";
        string subscriptionsJson =
            "[{\"sourceResourceId\":\"" + resourceId
            + "\",\"subscriptionName\":\"orders\",\"collectionStatus\":\"Succeeded\",\"destinationKind\":\"WebHook\",\"deliveryAuthentication\":\"entra-webhook\"}]";
        var package = CreatePackage(
            ("resources.json", resourcesJson),
            ("event-grid-subscriptions.json", subscriptionsJson));
        var engineType = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, engineType.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("sec-base-036"), registry);
        FindingAnalysisContext context = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };

        IReadOnlyList<Finding> findings = await engine.AnalyzeAsync(new GraphSnapshot(), context, CancellationToken.None);

        findings.Should().BeEmpty();
        context.HeldCheckLedger!.HasResourceCoverageGap.Should().BeFalse();
        ResourceAnalysisCoverageDetail? coverage = context.HeldCheckLedger.ResourceCoverage;
        coverage.Should().NotBeNull();
        coverage!.State.Should().Be("complete");
        coverage.Rows.Should().ContainSingle(row =>
            row.State == "evaluated_without_findings"
            && row.Dimension == "event-grid-local-authentication");
    }

    [Theory]
    [InlineData("true", "false", true, true, false)]
    [InlineData("false", "true", true, true, false)]
    [InlineData("true", "true", true, false, false)]
    [InlineData("true", "false", false, false, false)]
    [InlineData("true", "false", true, true, true)]
    public async Task Pinned_storage_rows_hold_authority_only_when_explicit_observations_conflict(
        string first, string second, bool sameAccount, bool expectedConflict, bool fillCoverageWindow)
    {
        const string account = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/first";
        string secondAccount = sameAccount ? account.ToUpperInvariant() : account.Replace("/first", "/second", StringComparison.Ordinal);
        string filler = fillCoverageWindow
            ? string.Concat(Enumerable.Range(0, ResourceAnalysisCoverageProjection.MaximumVisibleRows)
                .Select(i => $$"""{"resourceType":"Microsoft.Example/unmapped","resourceId":"unmapped-{{i}}"},"""))
            : string.Empty;
        string resourcesJson = $$"""
            [
              {{filler}}
              {"resourceType":"Microsoft.Storage/storageAccounts","resourceId":"{{account}}",
               "properties":{"allowBlobPublicAccess":{{first}}} },
              {"resourceType":"Microsoft.Storage/storageAccounts","resourceId":"{{secondAccount}}",
               "properties":{"allowBlobPublicAccess":{{second}}} }
            ]
            """;
        var package = CreatePackage(resourcesJson);
        var type = typeof(AzureInventorySecurityBaselineFindingEngine);
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, type.Module.ModuleVersionId),
                AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        ]);
        var (engine, pinned) = CreateSut(package, CreatePack("cis-az-006"), registry);
        FindingAnalysisContext analysis = new()
        {
            RunId = pinned.RunId,
            ContextSnapshotId = pinned.ContextSnapshotId,
            EvidencePin = pinned.EvidencePin,
            HeldCheckLedger = new HeldCheckLedger(),
        };
        GraphSnapshot graph = new() { GraphSnapshotId = Guid.NewGuid() };
        var findings = await engine.AnalyzeAsync(graph, analysis, CancellationToken.None);

        FindingsStageContext context = new()
        {
            RunId = analysis.RunId,
            ContextSnapshotId = analysis.ContextSnapshotId,
            GraphSnapshot = graph,
            AnalysisContext = analysis,
            Snapshot = new FindingsSnapshot
            {
                FindingsSnapshotId = Guid.NewGuid(),
                RunId = analysis.RunId,
                ContextSnapshotId = analysis.ContextSnapshotId,
                GraphSnapshotId = graph.GraphSnapshotId,
                Findings = findings.ToList(),
            },
        };
        FindingsSnapshot snapshot = await new FindingsSnapshotEmitStage(NullLogger<FindingsSnapshotEmitStage>.Instance)
            .ExecuteAsync(context, CancellationToken.None);
        var coverage = RunFindingCoverageProjection.Build(snapshot).Summary!.AnalysisCoverage;
        Assert.NotNull(coverage);
        Assert.Equal(expectedConflict, AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot));

        if (!expectedConflict)
        {
            Assert.NotEmpty(findings);
            Assert.Empty(snapshot.ChecklistCoverage);
            Assert.DoesNotContain("unresolved_evidence_conflict", coverage.ReasonCodes);
            return;
        }

        Assert.Empty(findings);
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
        Assert.False(coverage.CanAssertAbsence);
        Assert.Contains("unresolved_evidence_conflict", coverage.ReasonCodes);
        Assert.Equal(package.PackageId, coverage.ResourceCoverage!.EvidenceArtifactId);
        Assert.Equal(fillCoverageWindow ? 1 : 0, coverage.ResourceCoverage.OmittedRows);
        var row = Assert.Single(coverage.ResourceCoverage.Rows, r => r.Reason == "unresolved_evidence_conflict");
        Assert.Equal("AllowBlobPublicAccess", row.Dimension);
        Assert.Equal("unresolved_evidence_conflict", row.Reason);
        Assert.Null(row.FindingCount);
        Finding note = Assert.Single(snapshot.ChecklistCoverage);
        Assert.Equal(FindingClassification.ChecklistCoverage, note.Classification);
        Assert.Equal(FindingEnforcementTier.Advisory, note.EnforcementTier);
        Assert.Empty(note.EvidenceRefs);
        using var document = JsonDocument.Parse(note.Properties["evidenceContradiction.review.v1"]);
        var evidence = document.RootElement;
        Assert.Equal(analysis.RunId, evidence.GetProperty("runId").GetGuid());
        Assert.Equal(analysis.ContextSnapshotId, evidence.GetProperty("contextSnapshotId").GetGuid());
        Assert.Equal(package.PackageId, evidence.GetProperty("artifactId").GetGuid());
        Assert.False(evidence.TryGetProperty("captureUtc", out _));
        string digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(resourcesJson)));
        Assert.Equal(digest, evidence.GetProperty("resourcesSha256").GetString());
        int offset = fillCoverageWindow ? ResourceAnalysisCoverageProjection.MaximumVisibleRows : 0;
        string firstRef = $"package/{package.PackageId:N}/resources.json/{offset}/properties/allowBlobPublicAccess";
        string secondRef = $"package/{package.PackageId:N}/resources.json/{offset + 1}/properties/allowBlobPublicAccess";
        var observations = evidence.GetProperty("observations");
        Assert.Equal(2, observations.GetArrayLength());
        Assert.Equal(first, observations[0].GetProperty("value").GetString());
        Assert.Equal(second, observations[1].GetProperty("value").GetString());
        Assert.Equal(firstRef, observations[0].GetProperty("evidenceReference").GetString());
        Assert.Equal(secondRef, observations[1].GetProperty("evidenceReference").GetString());
        Assert.All(observations.EnumerateArray(), observation =>
            Assert.Equal("RecordedInSameCapture", observation.GetProperty("provenance").GetString()));
        string export = CareerExportCoverageHonestyComposer.FormatPlainText(new(
            new(analysis.RunId.ToString("D"), null, true, 1), 1, false, null, FindingsSnapshot: snapshot));
        Assert.Contains("unresolved evidence conflict", export, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("absence of findings cannot be established", export, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("does not establish the effective setting", export, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(firstRef, export);
        Assert.Contains(secondRef, export);
        Assert.Contains(digest, export);

        // Reusing the ledger does not attach the evidence to another context.
        Guid otherContext = Guid.NewGuid();
        var other = await new FindingsSnapshotEmitStage(NullLogger<FindingsSnapshotEmitStage>.Instance)
            .ExecuteAsync(new FindingsStageContext
            {
                RunId = analysis.RunId,
                ContextSnapshotId = otherContext,
                GraphSnapshot = graph,
                AnalysisContext = analysis,
                Snapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = Guid.NewGuid(),
                    RunId = analysis.RunId,
                    ContextSnapshotId = otherContext,
                    GraphSnapshotId = graph.GraphSnapshotId,
                },
            }, CancellationToken.None);
        Assert.Empty(other.ChecklistCoverage);

        // Reject tampered stored pointers rather than rendering them in durable exports.
        note.Properties["evidenceContradiction.review.v1"] =
            note.Properties["evidenceContradiction.review.v1"].Replace(firstRef, "https://example.invalid/", StringComparison.Ordinal);
        string tamperedExport = CareerExportCoverageHonestyComposer.FormatPlainText(new(
            new(analysis.RunId.ToString("D"), null, true, 1), 1, false, null, FindingsSnapshot: snapshot));
        Assert.DoesNotContain("example.invalid", tamperedExport);
        Assert.DoesNotContain(secondRef, tamperedExport);
    }

    private static (AzureInventorySecurityBaselineFindingEngine Engine, FindingAnalysisContext Context) CreateSut(
        AzureExtractorPackageDownloadRecord package,
        ComplianceRulePack? rulePack = null,
        AnalyticalCapabilityRegistry? registry = null)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(static provider => provider.GetCurrentScope()).Returns(TestScope);

        Mock<IAzureExtractorPackageRepository> packageRepository = new();
        packageRepository
            .Setup(static repository =>
                repository.TryGetLatestCollectionTimestampUtcInScopeAsync(
                    It.IsAny<ScopeContext>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(DateTime.UtcNow);
        EffectfulFindingEngineTestSupport.SetupAzurePinnedDownload(packageRepository, TestScope, package);

        FindingAnalysisContext context = EffectfulFindingEngineTestSupport.CreateAzurePinnedContext(package.PackageId);

        AzureInventorySecurityBaselineFindingEngine engine = new(
            scopeProvider.Object,
            packageRepository.Object,
            new StubComplianceRulePackProvider(rulePack ?? CreateFailOpenPack()),
            TimeProvider.System,
            Options.Create(new RoiCostEvidenceFreshnessOptions { StaleAfterDays = 30 }),
            registry);

        return (engine, context);
    }

    private static (AzureInventorySecurityBaselineFindingEngine Engine, FindingAnalysisContext? Context) CreateSutWithoutPin()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(static provider => provider.GetCurrentScope()).Returns(TestScope);

        Mock<IAzureExtractorPackageRepository> packageRepository = new();
        packageRepository
            .Setup(static repository =>
                repository.TryGetLatestCollectionTimestampUtcInScopeAsync(
                    It.IsAny<ScopeContext>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(DateTime.UtcNow);

        AzureInventorySecurityBaselineFindingEngine engine = new(
            scopeProvider.Object,
            packageRepository.Object,
            new StubComplianceRulePackProvider(CreateFailOpenPack()),
            TimeProvider.System,
            Options.Create(new RoiCostEvidenceFreshnessOptions { StaleAfterDays = 30 }));

        return (engine, null);
    }

    private static AzureExtractorPackageDownloadRecord CreatePackage(string resourcesJson) =>
        CreatePackage(("resources.json", resourcesJson));

    private static AzureExtractorPackageDownloadRecord CreatePackage(params (string Name, string Content)[] entries)
    {
        return new AzureExtractorPackageDownloadRecord
        {
            PackageId = Guid.NewGuid(),
            PackageBytes = BuildZip(entries),
        };
    }

    private static byte[] BuildZip(params (string Name, string Content)[] entries)
    {
        using MemoryStream zipStream = new();

        using (ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string name, string content) in entries)
            {
                ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);

                using Stream entryStream = entry.Open();

                entryStream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return zipStream.ToArray();
    }

    private static ComplianceRulePack CreateFailOpenPack() =>
        new()
        {
            RulePackId = "inventory-security-fail-open",
            Name = "Inventory security fail-open",
            Version = "1",
            Rules =
            [
                new ComplianceRule
                {
                    RuleId = "cost-opt-001",
                    ControlId = "c",
                    ControlName = "n",
                    AppliesToCategory = "cat",
                    RequiredNodeType = "t",
                    RequiredEdgeType = "e",
                    Description = "d",
                },
            ],
        };

    private static ComplianceRulePack CreatePack(params string[] ruleIds) =>
        new()
        {
            RulePackId = "inventory-security-policy-test",
            Name = "Inventory security policy test",
            Version = "1",
            Rules = ruleIds
                .Select(
                    static ruleId => new ComplianceRule
                    {
                        RuleId = ruleId,
                        ControlId = "c",
                        ControlName = "n",
                        AppliesToCategory = "cat",
                        RequiredNodeType = "t",
                        RequiredEdgeType = "e",
                        Description = "d",
                    })
                .ToList(),
        };

    private sealed class StubComplianceRulePackProvider(ComplianceRulePack pack) : IComplianceRulePackProvider
    {
        private readonly ComplianceRulePack _pack = pack ?? throw new ArgumentNullException(nameof(pack));

        public Task<ComplianceRulePack> GetRulePackAsync(CancellationToken ct) => Task.FromResult(_pack);
    }
}
