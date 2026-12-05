using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.RemediationMetrics;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.InfraEvidence.RemediationWaves;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class RemediationPortfolioWorkbenchHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly ProjectScopeKey Project = ProjectScopeKey.Create(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
    private static readonly Guid IssuerTenant = Guid.NewGuid();
    private const string Route = "/v1/infra-evidence/remediation-factory/summary";

    [Theory]
    [InlineData("current")]
    [InlineData("policy_changed_before_read")]
    [InlineData("policy_changed_during_read")]
    [InlineData("review_withdrawn_during_read")]
    [InlineData("review_replaced_during_read")]
    public async Task Mounted_workbench_requires_the_current_signed_review_and_live_policy(string scenario)
    {
        var root = Directory.CreateTempSubdirectory("fnd121-mounted-review-");
        try
        {
            Guid reviewer = Guid.NewGuid();
            using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            string section = SignedReviewedPortfolioWorkbenchSource.Section;
            string scopeSection = $"{section}:Scopes:{Project.TenantId:N}:{Project.WorkspaceId:N}:{Project.ProjectId:N}";
            var settings = new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = root.FullName,
                [scopeSection + ":Enabled"] = "true",
                [scopeSection + ":KeyId"] = "http-fixture",
                [scopeSection + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            };
            string folder = Path.Combine(root.FullName, Project.TenantId.ToString("N"),
                Project.WorkspaceId.ToString("N"), Project.ProjectId.ToString("N"));
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, Project.ProjectId.ToString("N") + SignedReviewedPortfolioWorkbenchSource.Suffix);
            var seed = new Seed();
            var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            var input = await seed.ReviewAsync(now);
            seed.Inventory.Invocations.Clear(); // Separate fixture signing from the mounted request's reads.
            var review = new SignedReviewedPortfolioWorkbenchSource.Attestation(
                SignedReviewedPortfolioWorkbenchSource.Purpose, 1, now.AddMinutes(-1),
                [$"jwt:{IssuerTenant:D}:{reviewer:D}"], input);
            Publish(review);

            if (scenario == "policy_changed_before_read")
                seed.AdvancePolicy();
            if (scenario == "policy_changed_during_read")
                seed.OnInventoryRead = seed.AdvancePolicy;
            if (scenario == "review_withdrawn_during_read")
                seed.OnInventoryRead = () => File.Delete(file);
            if (scenario == "review_replaced_during_read")
                seed.OnInventoryRead = () => Publish(review with { IssuedAt = now.AddMinutes(-2) });

            using var host = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
                builder.ConfigureTestServices(seed.Register);
            });
            using var client = host.CreateClient();

            JsonElement granted = await ReadAsync(client, reviewer);
            if (scenario != "current")
            {
                AssertHeld(granted);
                var expectedGap = scenario is "review_withdrawn_during_read" or "review_replaced_during_read"
                    ? "reviewed_capture_changed_or_withdrawn" : "reviewed_policy_changed_or_unavailable";
                Assert.Contains(granted.GetProperty("evidenceGaps").EnumerateArray(), x => x.GetString() == expectedGap);
                Assert.Equal(scenario == "policy_changed_before_read" ? 0 : 1, seed.Inventory.Invocations.Count);
                return;
            }

            Assert.Equal("feasible_within_modeled_bounds", granted.GetProperty("status").GetString());
            var staged = granted.GetProperty("stagedAlternative");
            Assert.Equal("staged", staged.GetProperty("rolloutId").GetString());
            Assert.Equal(new[] { "first", "second" }, staged.GetProperty("stageIds").EnumerateArray().Select(x => x.GetString()));
            Assert.Equal(2, staged.GetProperty("actionCount").GetInt32());
            Assert.Contains(granted.GetProperty("evidenceGaps").EnumerateArray(), x => x.GetString() == "verify-shared-failover");
            Assert.False(granted.GetProperty("authorizesExecution").GetBoolean());
            Assert.Single(seed.Inventory.Invocations);

            AssertHeld(await ReadAsync(client, Guid.NewGuid()));
            File.Delete(file);
            AssertHeld(await ReadAsync(client, reviewer));
            Assert.Single(seed.Inventory.Invocations);

            void Publish(SignedReviewedPortfolioWorkbenchSource.Attestation current)
            {
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(current, SignedReviewedOperationalPlanSource.Wire);
                byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
                File.WriteAllBytes(file, JsonSerializer.SerializeToUtf8Bytes(
                    new OperationalRouteEvidenceEnvelope("http-fixture", payload, signature)));
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static void AssertHeld(JsonElement advisory)
    {
        Assert.Equal("insufficient_evidence", advisory.GetProperty("status").GetString());
        Assert.True(!advisory.TryGetProperty("stagedAlternative", out var alternative) || alternative.ValueKind == JsonValueKind.Null);
        Assert.False(advisory.GetProperty("authorizesExecution").GetBoolean());
    }

    private async Task<JsonElement> ReadAsync(HttpClient client, Guid actor)
    {
        using RSA signer = RSA.Create();
        signer.ImportFromPem(factory.PrivatePemForTests);
        var claims = new Claim[]
        {
            new("sub", $"fnd121-fixture-{actor:D}"), new("oid", actor.ToString("D")), new("tid", IssuerTenant.ToString("D")),
            new("scp", "user_impersonation"), new("roles", ArchLucidRoles.Reader), new("name", "Portfolio proof fixture"),
            new("tenant_id", Project.TenantId.ToString("D")), new("workspace_id", Project.WorkspaceId.ToString("D")),
            new("project_id", Project.ProjectId.ToString("D")),
        };
        var token = new JwtSecurityToken(JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience, claims, DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow.AddMinutes(20), new SigningCredentials(new RsaSecurityKey(signer.ExportParameters(true)),
                SecurityAlgorithms.RsaSha256));
        using var request = new HttpRequestMessage(HttpMethod.Get, Route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        request.Headers.Add("x-tenant-id", Project.TenantId.ToString("D"));
        request.Headers.Add("x-workspace-id", Project.WorkspaceId.ToString("D"));
        request.Headers.Add("x-project-id", Project.ProjectId.ToString("D"));
        using var response = await client.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected summary 200, received {(int)response.StatusCode}: {content}");
        using var body = JsonDocument.Parse(content);
        return body.RootElement.GetProperty("portfolioAdvisory").Clone();
    }

    private sealed class Seed
    {
        internal Mock<IAzureInventorySnapshotRepository> Inventory { get; } = new(MockBehavior.Strict);
        private readonly Mock<IProjectScopedOperationalSecurityFindingRepository> findings = new(MockBehavior.Strict);
        private readonly Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
        private readonly Mock<ISecurityEvidenceCutPointRepository> cuts = new(MockBehavior.Strict);
        private readonly Mock<IRemediationPatternMatchRepository> matches = new(MockBehavior.Strict);
        private readonly Mock<IRemediationPatternRepository> patterns = new(MockBehavior.Strict);
        private VersionedOperationalSafetyPolicy effectivePolicy = new(Guid.NewGuid(), new(MaximumCriticalOutages: 1));

        internal Action? OnInventoryRead { get; set; }

        internal void AdvancePolicy() => effectivePolicy = new(Guid.NewGuid(), new(MaximumCriticalOutages: 0));

        internal async Task<ReviewedPortfolioWorkbenchInput> ReviewAsync(DateTimeOffset now)
        {
            var snapshot = ProjectSnapshotScopeKey.Create(Project, Guid.NewGuid());
            Guid patternId = Guid.NewGuid(), versionId = Guid.NewGuid();
            var version = new RemediationPatternVersionRecord
            {
                TenantId = Project.TenantId, PatternId = patternId, VersionId = versionId,
                Version = "1", Status = RemediationPatternStatus.Approved,
            };
            patterns.Setup(r => r.TryGetCurrentApprovedVersionAsync(Project.TenantId, patternId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RemediationPatternApprovedVersionRecord
                {
                    Pattern = new RemediationPatternRecord { TenantId = Project.TenantId, PatternId = patternId, CurrentApprovedVersion = "1" },
                    Version = version,
                });
            Inventory.Setup(r => r.TryGetBySnapshotIdAsync(
                    It.Is<ScopeContext>(s => Project.Matches(s.TenantId, s.WorkspaceId, s.ProjectId)), snapshot.SnapshotId,
                    It.IsAny<CancellationToken>()))
                .Callback(() => OnInventoryRead?.Invoke())
                .ReturnsAsync(new AzureInventorySnapshotRecord
                {
                    TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId,
                    SnapshotId = snapshot.SnapshotId, CapturedUtc = now.AddMinutes(-2).UtcDateTime, ContentHashSha256 = new byte[32],
                    CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
                });
            var rows = Enumerable.Range(0, 2).Select(_ => new OperationalSecurityFindingRecord
            {
                FindingId = Guid.NewGuid(), TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId,
                ProjectId = Project.ProjectId, CloudResourceId = Guid.NewGuid(), Status = OperationalSecurityFindingStatus.Open,
            }).ToArray();
            findings.Setup(r => r.ListByIdsInScopeAsync(Project, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectScopeKey _, IReadOnlyList<Guid> ids, CancellationToken _) =>
                    rows.Where(x => ids.Contains(x.FindingId)).ToArray());

            PortfolioActionProposal[] actions = rows.Select(finding =>
            {
                var match = new RemediationPatternMatchResultRecord
                {
                    MatchResultId = Guid.NewGuid(), TenantId = Project.TenantId, FindingId = finding.FindingId, PatternId = patternId,
                    VersionId = versionId, IsActive = true, MatchKind = RemediationPatternMatchKind.ExactMatch,
                    PatternKey = "fixture", PatternVersion = "1",
                };
                matches.Setup(r => r.TryGetActiveMatchInScopeAsync(Project, finding.FindingId, It.IsAny<CancellationToken>())).ReturnsAsync(match);
                return new PortfolioActionProposal(Guid.NewGuid(), "fixture-action", finding.CloudResourceId!.Value,
                    patternId, versionId, [finding.FindingId], [RemediationPortfolioGraphBuilder.Reference(finding),
                        RemediationPortfolioGraphBuilder.Reference(version), RemediationPortfolioGraphBuilder.Reference(match)]);
            }).ToArray();
            Guid[] findingIds = rows.Select(x => x.FindingId).ToArray();
            var facts = rows.Select(RemediationPortfolioGraphBuilder.Reference).ToArray();
            var cause = new PortfolioCauseProposal(Guid.NewGuid(), findingIds, PortfolioSupport.Reviewed, facts);
            var scenario = new PortfolioScenarioProposal(Guid.NewGuid(), cause.Key, findingIds, PortfolioSupport.Reviewed, facts);
            var binding = new PortfolioBinding(snapshot, new string('0', 64), "policy-v1", "engine-v1", "risk-v1");
            var proposal = new RemediationPortfolioProposal(binding, true, actions, [cause], [scenario], [],
                [new(scenario.Key, actions.Select(a => a.Key).ToArray(), PortfolioSupport.Reviewed, facts)]);
            string proposalDigest = RemediationPortfolioGraphBuilder.ComputeProposalSha256(proposal);
            var reader = new RemediationPortfolioGraphReader(Inventory.Object, findings.Object, paths.Object, cuts.Object, matches.Object, patterns.Object);
            var graph = await reader.ReadAsync(snapshot, proposal, proposalDigest);
            string[] ids = graph.Actions.Select(x => x.Id).ToArray();
            Assert.Equal(2, ids.Length);
            var pin = new PortfolioOptimizationPin(binding, graph.GraphSha256);
            var planning = new PortfolioOptimizationRequest(pin, "objective-v1", "limits-v1", new("USD", 10, [], 10),
                [new(Assert.Single(graph.Scenarios).Id, 10)], ids.Select(id => new PortfolioActionEstimate(id, "reviewed-cost",
                    new(1, PortfolioEstimateKind.ReviewedEstimate), [], PortfolioEstimateKind.ReviewedEstimate,
                    new(0, PortfolioEstimateKind.ReviewedEstimate))).ToArray(), ids,
                new(pin, "ranking-v1", findingIds, 2), new(1_000, 100, TimeSpan.FromSeconds(2)));
            OperationalPolicyWindow Window(int start, int end) => new(now.AddMinutes(start), now.AddMinutes(end));
            var scope = new OperationalDependencyScope(Project.TenantId, Project.WorkspaceId, Project.ProjectId);
            var policy = OperationalSafetyPolicyRules.Resolve(scope, "orders", null, effectivePolicy);
            var staged = new Rollout("staged", RolloutKind.Staged,
                [new("first", Window(1, 2), [ids[0]]), new("second", Window(2, 3), [ids[1]])], [],
                [new("world", "review", [Evidence("first", [ids[0]]), Evidence("second", ids)], [], [])]);
            var incomplete = new Rollout("unknown", RolloutKind.Full, [new("deploy", Window(1, 3), ids)], [],
                [new("world", "review", [Evidence("deploy", ids)], [], [new(ids, "verify-shared-failover")])]);
            var request = new Request(planning, new([new("orders", true, policy)], [staged, incomplete]), 4);
            return new(now.AddMinutes(10), proposalDigest, proposal, Assert.IsType<Pin>(PinReviewedInput(graph, request)), request);

            static ServiceEvidence Evidence(string stage, string[] actionIds) => new(stage, "orders", actionIds,
                "reviewed-stage", null, null, null, true);
        }

        internal void Register(IServiceCollection services)
        {
            Mock<ITenantRepository> tenants = new();
            tenants.Setup(r => r.GetByIdAsync(Project.TenantId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantRecord { Id = Project.TenantId, Tier = TenantTier.Standard });
            Mock<IRemediationFactoryMetricsService> metrics = new();
            metrics.Setup(s => s.GetMetricsAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RemediationFactoryMetrics());
            Mock<IProjectScopedRemediationInstanceRepository> instances = new();
            instances.Setup(r => r.CountOpenInstancesByStatusInScopeAsync(Project, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, int>());
            Mock<IRemediationWaveService> waves = new();
            waves.Setup(s => s.ListWavesAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
            waves.Setup(s => s.GetMemberCountsByScopeAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, int>());
            Mock<ITenantSettingsRepository> settings = new();
            settings.Setup(r => r.ReadOperationalSafetySettingsAsync(Project.TenantId, It.IsAny<string>(), It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new TenantOperationalSafetySettingValues(null, OperationalSafetyPolicyCodec.Encode(effectivePolicy)));
            services.AddSingleton(tenants.Object);
            services.AddSingleton(settings.Object);
            services.AddSingleton(metrics.Object);
            services.AddSingleton(instances.Object);
            services.AddSingleton(waves.Object);
            services.AddSingleton(Inventory.Object);
            services.AddSingleton(findings.Object);
            services.AddSingleton(paths.Object);
            services.AddSingleton(cuts.Object);
            services.AddSingleton(matches.Object);
            services.AddSingleton(patterns.Object);
        }
    }
}
