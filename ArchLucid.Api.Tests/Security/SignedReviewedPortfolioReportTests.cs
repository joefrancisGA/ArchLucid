using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationMetrics;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedReviewedPortfolioReportTests
{
    [Fact]
    public async Task Summary_keeps_the_original_metrics_result_and_never_reads_an_unprovisioned_portfolio()
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var expected = new RemediationFactoryWorkbenchSummary();
        var summaries = new Mock<IRemediationFactoryWorkbenchQueryService>(MockBehavior.Strict);
        summaries.Setup(service => service.GetSummaryAsync(scope, CancellationToken.None)).ReturnsAsync(expected);
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(scope);
        var http = new DefaultHttpContext();
        var controller = new RemediationFactoryWorkbenchController(summaries.Object, scopes.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        var summary = Assert.IsType<OkObjectResult>(await controller.GetSummary());
        Assert.Same(expected, summary.Value);

        http.Request.QueryString = new QueryString("?view=reviewed-portfolio");
        var report = Assert.IsType<JsonResult>(await controller.GetSummary());
        Assert.Equal("private, no-store", http.Response.Headers.CacheControl.ToString());
        var document = System.Text.Json.JsonSerializer.SerializeToElement(report.Value);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, document.GetProperty("reportHtml").ValueKind);
        summaries.Verify(service => service.GetSummaryAsync(scope, CancellationToken.None), Times.Once());
    }

    [Theory]
    [InlineData(-1, 10, true)]
    [InlineData(1, 10, false)]
    [InlineData(-2, 0, false)]
    [InlineData(-1, 15, false)]
    public void Reviewed_portfolio_authority_obeys_current_utc_and_short_lifetime(int issuedMinutes, int expiryMinutes, bool expected)
    {
        var now = new DateTimeOffset(2026, 12, 5, 16, 0, 0, TimeSpan.Zero);
        var proof = new ReviewedPortfolioAttestation(SignedReviewedPortfolioReport.Purpose, 1,
            now.AddMinutes(issuedMinutes), now.AddMinutes(expiryMinutes), string.Empty, null!, null!, null!);

        Assert.Equal(expected, SignedReviewedPortfolioReport.IsCurrent(proof, now));
    }

    [Theory]
    [InlineData("reviewed")]
    [InlineData("missing-disruption")]
    [InlineData("wrong-scope")]
    [InlineData("policy-revision")]
    public async Task Signed_scope_and_reviewed_disruption_drive_the_existing_report(string variant)
    {
        var now = new DateTimeOffset(2026, 12, 5, 16, 0, 0, TimeSpan.Zero);
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var scope = ProjectSnapshotScopeKey.Create(project, Guid.NewGuid());
        var lookup = new ScopeContext { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var finding = new OperationalSecurityFindingRecord
        {
            FindingId = Guid.NewGuid(), TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            Status = OperationalSecurityFindingStatus.Open, CloudResourceId = Guid.NewGuid(),
        };
        var version = new RemediationPatternVersionRecord
        {
            PatternId = Guid.NewGuid(), VersionId = Guid.NewGuid(), TenantId = scope.TenantId, Version = "1",
            Status = RemediationPatternStatus.Approved,
        };
        var match = new RemediationPatternMatchResultRecord
        {
            MatchResultId = Guid.NewGuid(), TenantId = scope.TenantId, FindingId = finding.FindingId, PatternId = version.PatternId,
            VersionId = version.VersionId, IsActive = true, MatchKind = RemediationPatternMatchKind.ExactMatch,
            PatternKey = "pattern", PatternVersion = "1",
        };
        var clauseEvidence = new[] { RemediationPortfolioGraphBuilder.Reference(finding) };
        var action = new PortfolioActionProposal(Guid.NewGuid(), "strengthen-control", finding.CloudResourceId!.Value,
            version.PatternId, version.VersionId, [finding.FindingId],
            [.. clauseEvidence, RemediationPortfolioGraphBuilder.Reference(version), RemediationPortfolioGraphBuilder.Reference(match)]);
        var actionNotSelected = new PortfolioActionProposal(Guid.NewGuid(), "isolate-segment", finding.CloudResourceId!.Value,
            version.PatternId, version.VersionId, [finding.FindingId],
            [.. clauseEvidence, RemediationPortfolioGraphBuilder.Reference(version), RemediationPortfolioGraphBuilder.Reference(match)]);
        var cause = new PortfolioCauseProposal(Guid.NewGuid(), [finding.FindingId], PortfolioSupport.Reviewed, clauseEvidence);
        var scenario = new PortfolioScenarioProposal(Guid.NewGuid(), cause.Key, [finding.FindingId], PortfolioSupport.Reviewed, clauseEvidence);
        var binding = new PortfolioBinding(scope, new string('0', 64), "v1", "v1", "v1");
        var proposal = new RemediationPortfolioProposal(binding, true, [action, actionNotSelected], [cause], [scenario], [],
            [new(scenario.Key, [action.Key], PortfolioSupport.Reviewed, clauseEvidence)]);
        var proposalPin = RemediationPortfolioGraphBuilder.ComputeProposalSha256(proposal);

        var snapshots = new Mock<IAzureInventorySnapshotRepository>(MockBehavior.Strict);
        snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(
                item => scope.Project.Matches(item.TenantId, item.WorkspaceId, item.ProjectId)), scope.SnapshotId, CancellationToken.None))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, SnapshotId = scope.SnapshotId,
                CapturedUtc = now.AddMinutes(-1).UtcDateTime, ContentHashSha256 = new byte[32],
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
            });
        var findings = new Mock<IProjectScopedOperationalSecurityFindingRepository>(MockBehavior.Strict);
        findings.Setup(repository => repository.ListByIdsInScopeAsync(project, It.IsAny<IReadOnlyList<Guid>>(), CancellationToken.None))
            .ReturnsAsync([finding]);
        var matches = new Mock<IRemediationPatternMatchRepository>(MockBehavior.Strict);
        matches.Setup(repository => repository.TryGetActiveMatchInScopeAsync(project, finding.FindingId, CancellationToken.None))
            .ReturnsAsync(match);
        var patterns = new Mock<IRemediationPatternRepository>(MockBehavior.Strict);
        patterns.Setup(repository => repository.TryGetCurrentApprovedVersionAsync(scope.TenantId, version.PatternId, CancellationToken.None))
            .ReturnsAsync(new RemediationPatternApprovedVersionRecord
            {
                Pattern = new RemediationPatternRecord { PatternId = version.PatternId, TenantId = scope.TenantId, CurrentApprovedVersion = "1" },
                Version = version,
            });
        var graphs = new RemediationPortfolioGraphReader(snapshots.Object, findings.Object,
            Mock.Of<ISecurityEvidencePathRepository>(MockBehavior.Strict), Mock.Of<ISecurityEvidenceCutPointRepository>(MockBehavior.Strict),
            matches.Object, patterns.Object);
        var graph = await graphs.ReadAsync(scope, proposal, proposalPin);
        Assert.Equal(2, graph.Actions.Count);
        string actionId = graph.Actions[0].Id;
        string actionId2 = graph.Actions[1].Id;
        Assert.True(graph.Actions[0].Eligible);
        Assert.True(graph.Actions[1].Eligible);
        var pin = new PortfolioOptimizationPin(binding, graph.GraphSha256);
        var plan = new PortfolioOptimizationRequest(pin, "v1", "v1", new("USD", 100, [], 10),
            [new(Assert.Single(graph.Scenarios).Id, 10)],
            [
                new(actionId, "review", new(1, PortfolioEstimateKind.ReviewedEstimate), [], PortfolioEstimateKind.ReviewedEstimate,
                    new(null, PortfolioEstimateKind.Unknown)),
                new(actionId2, "review", new(10_000, PortfolioEstimateKind.ReviewedEstimate), [], PortfolioEstimateKind.ReviewedEstimate,
                    new(null, PortfolioEstimateKind.Unknown)),
            ],
            [], new(pin, "v1", [finding.FindingId], 1), new(10_000, 256, TimeSpan.FromSeconds(1)));

        const string service = "orders";
        var opsScope = new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        var policy = new VersionedOperationalSafetyPolicy(Guid.NewGuid(), new(MaximumCriticalOutages: 1));
        var effective = OperationalSafetyPolicyRules.Resolve(opsScope, service, policy, null);
        var window = new OperationalPolicyWindow(now.AddMinutes(1), now.AddMinutes(11));
        var reviewed = variant != "missing-disruption";
        var world = new PortfolioUncertainty.Scenario("world", "independent-observer",
            reviewed ? [new("stage", service, [actionId], "observed", null, null, null, true)] : [],
            reviewed ? [new(service, new(window.FromUtc, window.FromUtc.AddSeconds(25)), [actionId],
                PortfolioEstimateKind.ReviewedEstimate, "reviewed-25s")] : [],
            reviewed ? [] : [new([actionId], "verify-outage-bound")]);
        var request = new PortfolioUncertainty.Request(plan,
            new([new(service, true, effective)], [new("full", PortfolioUncertainty.RolloutKind.Full,
                [new("stage", window, [actionId])], [], [world])]), 4);
        var reviewedPin = PortfolioUncertainty.PinReviewedInput(graph, request);
        Assert.NotNull(reviewedPin);

        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(lookup);
        var settings = new Mock<ITenantSettingsRepository>(MockBehavior.Strict);
        var storedPolicy = variant == "policy-revision" ? policy with { Revision = Guid.NewGuid() } : policy;
        settings.Setup(repo => repo.ReadOperationalSafetySettingsAsync(scope.TenantId, It.IsAny<string>(), It.IsAny<string?>(), CancellationToken.None))
            .ReturnsAsync(new TenantOperationalSafetySettingValues(OperationalSafetyPolicyCodec.Encode(storedPolicy), null));
        var livePolicies = new OperationalSafetyPolicySettings(settings.Object, scopes.Object, Mock.Of<IArchLucidUnitOfWorkFactory>(),
            Mock.Of<IAuditService>(), NullLogger<OperationalSafetyPolicySettings>.Instance);
        var clock = new Clock(now);
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var folder = Directory.CreateTempSubdirectory("fnd121-reviewed-");
        try
        {
            var caller = variant == "wrong-scope" ? ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()) : project;
            string baseSection = SignedReviewedPortfolioReport.Section;
            string exact = $"{baseSection}:Scopes:{caller.TenantId:N}:{caller.WorkspaceId:N}:{caller.ProjectId:N}";
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{baseSection}:Enabled"] = "true", [$"{baseSection}:SpoolRoot"] = folder.FullName,
                [$"{exact}:Enabled"] = "true", [$"{exact}:KeyId"] = "portfolio-review",
                [$"{exact}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();

            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
                new ReviewedPortfolioAttestation(SignedReviewedPortfolioReport.Purpose, 1, now.AddMinutes(-1), now.AddMinutes(2),
                    proposalPin, proposal, reviewedPin, request), SignedReviewedOperationalPlanSource.Wire);
            var signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            string directory = Directory.CreateDirectory(Path.Combine(folder.FullName, caller.TenantId.ToString("N"),
                caller.WorkspaceId.ToString("N"), caller.ProjectId.ToString("N"))).FullName;
            string path = Path.Combine(directory, caller.ProjectId.ToString("N") + SignedReviewedPortfolioReport.Suffix);
            await File.WriteAllBytesAsync(path, JsonSerializer.SerializeToUtf8Bytes(
                new OperationalRouteEvidenceEnvelope("portfolio-review", payload, signature)));

            var reader = new SignedReviewedPortfolioReport(configuration, clock, graphs, new BoundedRemediationPortfolioOptimizer(clock), livePolicies,
                new RemediationPortfolioExplanationService(clock));
            string? html = await reader.ReadAsync(caller, CancellationToken.None);

            if (variant is "wrong-scope" or "policy-revision")
                Assert.Null(html);
            else if (variant == "missing-disruption")
            {
                Assert.Contains("verify-outage-bound", html);
                Assert.Contains("<h2>No recommendation</h2>", html);
            }
            else
            {
                Assert.NotNull(html);
                Assert.True(
                    html.Contains("<h2>Recommended for review</h2>", StringComparison.Ordinal)
                    || html.Contains("<h2>Validated candidate for review</h2>", StringComparison.Ordinal));
                Assert.Contains("<strong>Worst modeled disruption (service-seconds)</strong> 25</p>", html);
                Assert.Contains("id=\"reviewed-plan\"", html);
                Assert.Contains("Inspect excluded action", html);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
