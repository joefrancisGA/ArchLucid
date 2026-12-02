using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.ProductLine;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using FluentAssertions;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace ArchLucid.Api.Tests.OperationalSecurity;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class OperationalSecurityPathsControllerDownloadHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    [Theory]
    [InlineData(AzureInventoryCaptureStatus.Succeeded, "unknown", "path_engines")]
    [InlineData(AzureInventoryCaptureStatus.Partial, "incomplete", "inventory_capture")]
    public async Task Empty_report_and_download_do_not_assert_absence_without_complete_coverage(
        AzureInventoryCaptureStatus captureStatus, string expectedState, string missingSource)
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        Guid snapshotId = Guid.NewGuid();
        var key = ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotId);
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(r => r.TryGetBySnapshotIdAsync(
                It.Is<ScopeContext>(s => s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId, CapturedUtc = DateTime.UtcNow.AddMinutes(-5),
                CaptureStatus = captureStatus,
                CompletenessScore = captureStatus == AzureInventoryCaptureStatus.Partial ? 0.5m : 1m,
                ContentHashSha256 = new byte[32],
            });
        Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        paths.Setup(r => r.ListBySnapshotAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        paths.Setup(r => r.ListHopEdgeTypesBySnapshotAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
        ranks.Setup(r => r.ListBySnapshotAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new(MockBehavior.Strict);
        coverage.Setup(r => r.ListBySnapshotAsync(
                It.Is<ScopeContext>(s => s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(tenants.Object);
            services.AddSingleton(snapshots.Object);
            services.AddSingleton(paths.Object);
            services.AddSingleton(ranks.Object);
            services.AddSingleton(coverage.Object);
            services.AddSingleton(Mock.Of<ISecurityEvidencePathExplanationRepository>(MockBehavior.Strict));
            services.AddSingleton(new SecureNowCoverageReceiptReader()); // No job or verified receipt.
        }));
        using HttpClient client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "SecureNow report reader", [ArchLucidRoles.Reader], scope.TenantId, scope.WorkspaceId, scope.ProjectId));
        client.DefaultRequestHeaders.Add(ProductLineHttpHeaderNames.Header, "security");
        client.DefaultRequestHeaders.Add("x-tenant-id", scope.TenantId.ToString("D"));
        client.DefaultRequestHeaders.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
        client.DefaultRequestHeaders.Add("x-project-id", scope.ProjectId.ToString("D"));

        string url = $"/v1/operational-security/paths/report?snapshotId={snapshotId:D}";
        using HttpResponseMessage inline = await client.GetAsync(url);
        using HttpResponseMessage download = await client.GetAsync(url + "&download=true");
        inline.StatusCode.Should().Be(HttpStatusCode.OK);
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentDisposition?.DispositionType.Should().Be("attachment");
        using JsonDocument inlineJson = JsonDocument.Parse(await inline.Content.ReadAsStringAsync());
        using JsonDocument downloadJson = JsonDocument.Parse(await download.Content.ReadAsStringAsync());
        JsonElement evidence = downloadJson.RootElement;
        JsonElement.DeepEquals(inlineJson.RootElement, evidence).Should().BeTrue();
        evidence.GetProperty("vulnerableAttackPaths").GetArrayLength().Should().Be(0);
        evidence.GetProperty("unevaluatedGroups").GetArrayLength().Should().Be(0);
        JsonElement analysisCoverage = evidence.GetProperty("analysisCoverage");
        analysisCoverage.GetProperty("state").GetString().Should().Be(expectedState);
        analysisCoverage.GetProperty("canAssertAbsence").GetBoolean().Should().BeFalse();
        analysisCoverage.GetProperty("missingSources").EnumerateArray().Select(value => value.GetString())
            .Should().Contain(missingSource);
    }

    [Theory]
    [InlineData("network")]
    [InlineData("shared-key")]
    [InlineData("tls")]
    public async Task Download_reuses_scoped_report_json_and_denies_foreign_project_before_provenance_read(string family)
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        Guid snapshotId = Guid.NewGuid(), pathId = Guid.NewGuid(), legacyPathId = Guid.NewGuid();
        Guid explanationId = Guid.NewGuid(), resourceId = Guid.NewGuid(), rowId = Guid.NewGuid();
        var key = ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotId);
        DateTime captured = DateTime.UtcNow.AddMinutes(-5);
        const string publicNetworkVersion = "azure-inventory-public-network-access/1";
        string version = family switch
        {
            "shared-key" => StorageSharedKeyVerification.CurrentVerifierVersion,
            "tls" => StorageMinimumTlsVerification.VerifierVersion,
            _ => publicNetworkVersion,
        };
        const string coverageText = "The explicit Azure property only, for the cited resource and snapshot.";
        var observation = new PublicNetworkAccessVerification(
            resourceId, PublicNetworkAccessVerificationOutcome.Contradicted, snapshotId, captured)
        {
            Evidence = new(publicNetworkVersion, scope.TenantId, scope.WorkspaceId, scope.ProjectId, rowId, "publicNetworkAccess", 24),
        };
        var sharedObservation = new StorageSharedKeyVerification(resourceId,
            StorageSharedKeyVerificationOutcome.Contradicted, snapshotId, captured, rowId)
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, ObservedEnabled = true,
        };
        var tlsObservation = new StorageMinimumTlsVerification(resourceId,
            StorageMinimumTlsOutcome.Contradicted, snapshotId, captured, rowId, "1.1")
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
        };
        var probe = new InventoryFalsificationProbe(InventoryFalsificationOutcome.Refuted, coverageText,
            family == "network" ? observation : null)
        {
            StorageSharedKeyAccess = family == "shared-key" ? sharedObservation : null,
            StorageMinimumTls = family == "tls" ? tlsObservation : null,
        };
        var foreignProbe = family switch
        {
            "shared-key" => probe with { StorageSharedKeyAccess = sharedObservation with { ProjectId = Guid.NewGuid() } },
            "tls" => probe with { StorageMinimumTls = tlsObservation with { ProjectId = Guid.NewGuid() } },
            _ => probe with { Verification = observation with
                { Evidence = observation.Evidence! with { ProjectId = Guid.NewGuid() } } },
        };

        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new TenantRecord { Id = id, Tier = TenantTier.Standard });
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(r => r.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScopeContext requested, Guid _, CancellationToken _) =>
                requested.TenantId == scope.TenantId && requested.WorkspaceId == scope.WorkspaceId &&
                requested.ProjectId == scope.ProjectId
                    ? new AzureInventorySnapshotRecord
                    {
                        SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                        ProjectId = scope.ProjectId, CapturedUtc = captured,
                        CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                        CompletenessScore = 1m, ContentHashSha256 = new byte[32],
                    }
                    : null);

        Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        paths.Setup(r => r.ListBySnapshotAsync(key, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new() { PathId = pathId, SnapshotId = snapshotId, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed },
                new() { PathId = legacyPathId, SnapshotId = snapshotId, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed },
            ]);
        paths.Setup(r => r.ListHopEdgeTypesBySnapshotAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
        ranks.Setup(r => r.ListBySnapshotAsync(key, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new() { PathId = pathId, SnapshotId = snapshotId, RankOrder = 1 },
                new() { PathId = legacyPathId, SnapshotId = snapshotId, RankOrder = 2 },
            ]);
        Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new(MockBehavior.Strict);
        coverage.Setup(r => r.ListBySnapshotAsync(
                It.Is<ScopeContext>(s => s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        Mock<ISecurityEvidencePathExplanationRepository> explanations = new(MockBehavior.Strict);
        explanations.Setup(r => r.ListLatestVerificationByPathsAsync(
                It.Is<ScopeContext>(s => s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                snapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { pathId, legacyPathId })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new(pathId, explanationId, captured.AddMinutes(1), probe),
                new(legacyPathId, Guid.NewGuid(), captured.AddMinutes(2), foreignProbe),
            ]);

        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        jobs.Setup(repo => repo.TryGetAsync(scope.ToProjectScopeKey(), snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecureNowAnalysisRecoveryJob
            {
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                SnapshotId = snapshotId, Outcome = "failed", SubscriptionId = "synthetic",
            });

        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(tenants.Object);
            services.AddSingleton(snapshots.Object);
            services.AddSingleton(paths.Object);
            services.AddSingleton(ranks.Object);
            services.AddSingleton(coverage.Object);
            services.AddSingleton(explanations.Object);
            services.AddSingleton(new SecureNowCoverageReceiptReader(jobs.Object));
        }));
        using HttpClient client = host.CreateClient();

        Task<HttpResponseMessage> ReadAsync(Guid projectId, bool download) =>
            SendAsync(projectId, $"/v1/operational-security/paths/report?snapshotId={snapshotId:D}" + (download ? "&download=true" : string.Empty));

        async Task<HttpResponseMessage> SendAsync(Guid projectId, string url)
        {
            string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "SecureNow report reader", [ArchLucidRoles.Reader], scope.TenantId, scope.WorkspaceId, projectId);
            using HttpRequestMessage request = new(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add(ProductLineHttpHeaderNames.Header, "security");
            request.Headers.Add("x-tenant-id", scope.TenantId.ToString("D"));
            request.Headers.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
            request.Headers.Add("x-project-id", projectId.ToString("D"));
            return await client.SendAsync(request);
        }

        using HttpResponseMessage inline = await ReadAsync(scope.ProjectId, download: false);
        inline.StatusCode.Should().Be(HttpStatusCode.OK);
        inline.Content.Headers.ContentDisposition.Should().BeNull();
        using HttpResponseMessage download = await ReadAsync(scope.ProjectId, download: true);
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        (download.Headers.CacheControl?.NoStore).Should().BeTrue();
        download.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        var attachment = download.Content.Headers.ContentDisposition;
        attachment.Should().NotBeNull();
        attachment!.DispositionType.Should().Be("attachment");
        (attachment.FileName?.Trim('"')).Should().Be($"securenow-attack-path-report-{snapshotId:N}.json");

        using JsonDocument inlineJson = JsonDocument.Parse(await inline.Content.ReadAsStringAsync());
        using JsonDocument downloadJson = JsonDocument.Parse(await download.Content.ReadAsStringAsync());
        JsonElement.DeepEquals(inlineJson.RootElement, downloadJson.RootElement).Should().BeTrue();
        JsonElement entries = downloadJson.RootElement.GetProperty("inventoryVerifications");
        entries.GetArrayLength().Should().Be(1);
        JsonElement row = entries[0];
        row.GetProperty("pathId").GetGuid().Should().Be(pathId);
        row.GetProperty("explanationId").GetGuid().Should().Be(explanationId);
        JsonElement verification = row.GetProperty("verification");
        verification.GetProperty("coverage").GetString().Should().Be(coverageText);
        JsonElement outcome = verification.GetProperty("outcome");
        if (outcome.ValueKind == JsonValueKind.Number)
            outcome.GetInt32().Should().Be((int)InventoryFalsificationOutcome.Refuted);
        else
            outcome.GetString().Should().BeEquivalentTo(nameof(InventoryFalsificationOutcome.Refuted));
        JsonElement source = verification.GetProperty(family switch
        {
            "shared-key" => "storageSharedKeyAccess",
            "tls" => "storageMinimumTls",
            _ => "verification",
        });
        source.GetProperty("snapshotId").GetGuid().Should().Be(snapshotId);
        source.GetProperty("capturedUtc").GetDateTime().Should().Be(captured);
        source.GetProperty("cloudResourceId").GetGuid().Should().Be(resourceId);
        JsonElement evidence = family == "network" ? source.GetProperty("evidence") : source;
        evidence.GetProperty(family == "tls" ? "version" : "verifierVersion").GetString().Should().Be(version);
        evidence.GetProperty("tenantId").GetGuid().Should().Be(scope.TenantId);
        evidence.GetProperty("workspaceId").GetGuid().Should().Be(scope.WorkspaceId);
        evidence.GetProperty("projectId").GetGuid().Should().Be(scope.ProjectId);
        evidence.GetProperty("resourceRowId").GetGuid().Should().Be(rowId);
        if (family == "tls")
        {
            source.GetProperty("observedVersion").GetString().Should().Be("1.1");
        }
        else
        {
            evidence.GetProperty("propertyKey").GetString().Should()
                .Be(family == "shared-key" ? "allowSharedKeyAccess" : "publicNetworkAccess");
            evidence.GetProperty("maximumCaptureAgeHours").GetInt32().Should().Be(24);
            if (family == "shared-key")
                source.GetProperty("observedEnabled").GetBoolean().Should().BeTrue();
        }
        row.GetProperty("recordedUtc").GetDateTime().Should().Be(captured.AddMinutes(1));
        JsonElement provenance = row.GetProperty("verificationProvenance");
        provenance.GetProperty("schemaVersion").GetInt32().Should().Be(1);
        provenance.GetProperty("subjectId").GetGuid().Should().Be(pathId);
        provenance.GetProperty("sourceSnapshotId").GetGuid().Should().Be(snapshotId);
        provenance.GetProperty("evidenceRowId").GetGuid().Should().Be(rowId);
        provenance.GetProperty("verifierVersion").GetString().Should().Be(version);
        provenance.GetProperty("observedValue").GetString().Should().Be(family switch
        {
            "shared-key" => "true",
            "tls" => "1.1",
            _ => "Enabled",
        });
        JsonElement analysisCoverage = downloadJson.RootElement.GetProperty("analysisCoverage");
        analysisCoverage.GetProperty("state").GetString().Should().Be("failed");
        analysisCoverage.GetProperty("missingSources").EnumerateArray().Select(value => value.GetString())
            .Should().Contain("path_engines");
        downloadJson.RootElement.GetProperty("vulnerableAttackPaths").EnumerateArray()
            .Select(value => value.GetProperty("pathId").GetGuid()).Should().BeEquivalentTo(new[] { pathId, legacyPathId });
        analysisCoverage.GetProperty("canAssertAbsence").GetBoolean().Should().BeFalse(
            "even a complete capture does not establish absence if path analysis failed");

        using HttpResponseMessage foreign = await ReadAsync(Guid.NewGuid(), download: true);
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreign.Content.Headers.ContentDisposition.Should().BeNull();
        (await foreign.Content.ReadAsStringAsync()).Should().NotContain(version);
        paths.Verify(r => r.ListBySnapshotAsync(key, It.IsAny<CancellationToken>()), Times.Exactly(2));
        explanations.Verify(r => r.ListLatestVerificationByPathsAsync(
            It.IsAny<ScopeContext>(), snapshotId, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
