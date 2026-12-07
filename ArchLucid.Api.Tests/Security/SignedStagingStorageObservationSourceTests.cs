using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Source = ArchLucid.Api.Security.SignedStagingStorageObservationSource;
using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedStagingStorageObservationSourceTests
{
    [Theory]
    [InlineData("Staging", true, true)]
    [InlineData("Staging", false, false)]
    [InlineData("Production", true, false)]
    [InlineData("Development", true, false)]
    public void Registration_is_off_outside_an_explicitly_enabled_staging_host(string environment, bool enabled, bool expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { [$"{Source.Section}:Enabled"] = enabled.ToString() }).Build();
        var services = new ServiceCollection();
        var capabilities = new AnalyticalCapabilityRegistry([]);
        var baseline = AzureEvidenceAuthorityPolicy.Create(capabilities);
        services.AddSingleton(capabilities);
        services.AddSingleton(baseline);
        services.AddStagingStorageObservation(config, Host(environment));
        using var provider = services.BuildServiceProvider();
        Assert.Equal(expected, services.Any(d => d.ServiceType == typeof(IAuthorityContradictionObservationSource)));
        Assert.Equal(!expected, ReferenceEquals(baseline, provider.GetRequiredService<EvidenceAuthorityRegistry>()));
    }

    [Theory]
    [InlineData("exact")]
    [InlineData("agreement")]
    [InlineData("missing-arm")]
    [InlineData("bad-signature")]
    [InlineData("same-key")]
    [InlineData("wrong-purpose")]
    [InlineData("arm-fallback")]
    [InlineData("wrong-package")]
    [InlineData("wrong-account")]
    [InlineData("wrong-resource-id")]
    [InlineData("wrong-project")]
    [InlineData("wrong-run")]
    [InlineData("wrong-snapshot")]
    [InlineData("wrong-artifact")]
    [InlineData("wrong-context")]
    [InlineData("duplicate-receipt")]
    [InlineData("expired")]
    [InlineData("too-far-apart")]
    [InlineData("future")]
    [InlineData("different-version")]
    [InlineData("missing-version")]
    [InlineData("permission-unverified")]
    [InlineData("partial")]
    [InlineData("missing-value")]
    [InlineData("production")]
    public async Task Only_independent_current_disagreement_reaches_retention(string variant)
    {
        using var fixture = new Fixture();
        var (configuration, source) = await fixture.ConfigureAsync(variant);
        var scope = fixture.Pin.Binding.Scope;
        var ledger = new HeldCheckLedger();
        var planner = new EvidenceContradictionRetentionWorkPlanner(configuration, [source]);
        await planner.TryEnqueueForAuthorityRunAsync(
            new RunRecord
            {
                RunId = fixture.Pin.AssessmentId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId,
            },
            new FindingAnalysisContext
            {
                RunId = fixture.Pin.AssessmentId, ContextSnapshotId = scope.SnapshotId,
                ContextCanonicalFingerprint = fixture.Pin.Binding.EvidenceFingerprint, HeldCheckLedger = ledger,
            }, CancellationToken.None);

        var queued = ledger.DrainEvidenceContradictionRetentionWork();
        if (variant != "exact")
        {
            Assert.Empty(queued);
            return;
        }

        var item = Assert.IsType<EvidenceContradictionRetentionWorkItem>(Assert.Single(queued));
        Assert.Equal(fixture.Pin, item.Pin);
        Assert.Equal(fixture.Resource, item.Request.Authority.CloudResourceId);
        Assert.Equal(2, item.Evidence.Select(row => row.Assertion.EvidenceReference).Distinct().Count());
        await fixture.AssertRetainedAsync(item);
    }

    private sealed class Fixture : IDisposable
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        private static readonly FrozenClock Clock = new(Now);
        private readonly ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        private readonly string account = $"/subscriptions/{Guid.NewGuid():D}/resourceGroups/staging-fixture/providers/Microsoft.Storage/storageAccounts/stagingfixture";
        private readonly string packageDigest = new('b', 64);
        private readonly DirectoryInfo spool = Directory.CreateTempSubdirectory("storage-receipts-");
        private readonly DirectoryInfo artifacts = Directory.CreateTempSubdirectory("storage-retention-");

        internal EvidenceContradictionReporter.EvidencePin Pin { get; }
        internal Guid Resource { get; } = Guid.NewGuid();

        internal Fixture()
        {
            Guid snapshot = Guid.NewGuid();
            Pin = new(new(ProjectSnapshotScopeKey.Create(project, snapshot), new string('a', 64)), Guid.NewGuid(), snapshot);
        }

        internal async Task<(IConfiguration Configuration, Source Source)> ConfigureAsync(string variant)
        {
            using var graphSigner = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var armSigner = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var settings = new Dictionary<string, string?>
            {
                [$"{Source.Section}:Enabled"] = "true",
                [$"{Source.Section}:RunId"] = Pin.AssessmentId.ToString("D"),
                [$"{Source.Section}:CloudResourceId"] = Resource.ToString("D"),
                [$"{Source.Section}:AzureResourceId"] = account,
                [$"{Source.Section}:GraphPackageSha256"] = packageDigest,
            };
            string folder = Directory.CreateDirectory(Path.Combine(spool.FullName, project.TenantId.ToString("N"),
                project.WorkspaceId.ToString("N"), project.ProjectId.ToString("N"))).FullName;
            Register(Source.GraphSection, "graph", graphSigner);
            Register(Source.ArmSection, "arm", variant == "same-key" ? graphSigner : armSigner);

            StagingStorageObservationReceipt graph = new(Source.GraphPurpose, 1, Source.GraphPath, project.TenantId,
                project.WorkspaceId, project.ProjectId, Pin.AssessmentId, Pin.Binding.Scope.SnapshotId, Pin.EvidenceArtifactId,
                Pin.Binding.EvidenceFingerprint, Resource, account, "graph-receipt", "verified-version", true, true, true,
                Now.AddSeconds(-5), Now.AddSeconds(-8), Now.AddSeconds(10), packageDigest);
            var arm = graph with
            {
                Purpose = Source.ArmPurpose, CollectionPath = Source.ArmPath, GraphPackageSha256 = null,
                AllowBlobPublicAccess = false, ObservationId = "arm-receipt",
            };
            graph = variant switch
            {
                "arm-fallback" => graph with { CollectionPath = Source.ArmPath },
                "wrong-package" => graph with { GraphPackageSha256 = new string('c', 64) },
                _ => graph,
            };
            arm = variant switch
            {
                "agreement" => arm with { AllowBlobPublicAccess = true },
                "wrong-purpose" => arm with { Purpose = Source.GraphPurpose },
                "wrong-account" => arm with { AzureResourceId = account + "b" },
                "wrong-resource-id" => arm with { CloudResourceId = Guid.NewGuid() },
                "wrong-project" => arm with { ProjectId = Guid.NewGuid() },
                "wrong-run" => arm with { RunId = Guid.NewGuid() },
                "wrong-snapshot" => arm with { SnapshotId = Guid.NewGuid() },
                "wrong-artifact" => arm with { EvidenceArtifactId = Guid.NewGuid() },
                "wrong-context" => arm with { EvidenceFingerprint = new string('c', 64) },
                "duplicate-receipt" => arm with { ObservationId = graph.ObservationId },
                "expired" => arm with { ApplicableUntil = Now },
                "too-far-apart" => arm with { ObservedAt = Now.AddSeconds(-40), ApplicableFrom = Now.AddSeconds(-41) },
                "future" => arm with { ObservedAt = Now.AddSeconds(1), ApplicableFrom = Now.AddSeconds(-2) },
                "different-version" => arm with { ConfigurationVersion = "next-version" },
                "missing-version" => arm with { ConfigurationVersion = "" },
                "permission-unverified" => arm with { PermissionVerified = false },
                "partial" => arm with { CaptureComplete = false },
                "missing-value" => arm with { AllowBlobPublicAccess = null },
                _ => arm,
            };
            await PublishAsync(graph, graphSigner, "graph", Source.GraphSuffix);
            if (variant != "missing-arm")
                await PublishAsync(arm, variant is "same-key" or "bad-signature" ? graphSigner : armSigner, "arm", Source.ArmSuffix);

            var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            return (config, new(config, Host(variant == "production" ? "Production" : "Staging"), Clock));

            void Register(string section, string key, ECDsa signer)
            {
                string scopeKey = $"{section}:Scopes:{project.TenantId:N}:{project.WorkspaceId:N}:{project.ProjectId:N}";
                settings[$"{section}:Enabled"] = "true";
                settings[$"{section}:SpoolRoot"] = spool.FullName;
                settings[$"{scopeKey}:Enabled"] = "true";
                settings[$"{scopeKey}:KeyId"] = key;
                settings[$"{scopeKey}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());
            }

            Task PublishAsync(StagingStorageObservationReceipt receipt, ECDsa signer, string key, string suffix)
            {
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(receipt);
                byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
                return File.WriteAllBytesAsync(Path.Combine(folder, Pin.Binding.Scope.SnapshotId.ToString("N") + suffix),
                    JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope(key, payload, signature)));
            }
        }

        internal async Task AssertRetainedAsync(EvidenceContradictionRetentionWorkItem item)
        {
            var capabilities = new AnalyticalCapabilityRegistry([]);
            var authority = AzureEvidenceAuthorityPolicy.CreateWithStagingStorageObservation(capabilities);
            var reconciler = new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), authority, Clock);
            var engineering = new Mock<ICoverageEngineeringRepository>(MockBehavior.Strict);
            Guid caseId = Guid.NewGuid();
            CoverageEngineeringSignal? observation = null;
            engineering.Setup(r => r.ObserveAsync(project, It.IsAny<CoverageEngineeringSignal>(), It.IsAny<CancellationToken>()))
                .Callback<ProjectScopeKey, CoverageEngineeringSignal, CancellationToken>((_, signal, _) => observation = signal)
                .Returns(Task.CompletedTask);
            engineering.Setup(r => r.FindOpenContradictionCaseIdAsync(project, It.IsAny<string>(), "authority", Pin.AssessmentId,
                    Pin.EvidenceArtifactId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectScopeKey _, string subject, string _, Guid _, Guid _, CancellationToken _) =>
                    observation?.SubjectKey == subject ? (Guid?)caseId : null);
            var scope = new ScopeContext { TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId };
            var scopeProvider = new Mock<IScopeContextProvider>();
            scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);
            var artifact = new EvidenceContradictionArtifact(new LocalFileArtifactBlobStore(artifacts.FullName, scopeProvider.Object),
                NullLogger<EvidenceContradictionArtifact>.Instance);
            var workflow = new EvidenceContradictionWorkflow(reconciler, new EvidenceContradictionReporter(engineering.Object), artifact);
            var retained = await workflow.AssessAndRetainAsync(item.Request, item.Evidence, item.PlausibleSeverity,
                item.Materiality, Pin, CancellationToken.None);
            Assert.Equal(Reconciliation.Outcome.Inconclusive, retained.Reconciliation.Outcome);
            var canonical = retained.Reconciliation.Original.Observations
                .Select(row => Assert.IsType<EvidenceAuthority.EvidenceReceipt>(row.Canonical)).ToArray();
            Assert.Equal(EvidenceAuthority.Reason.EqualPrecedenceDisagreement,
                authority.Assess(item.Request.Authority, canonical).Reason);
            Assert.NotNull(retained.RecordedDigest);
            var reader = await workflow.ReadRetainedReviewAsync(Pin, retained.RecordedDigest, false, CancellationToken.None);
            Assert.NotNull(reader);
            Assert.Equal(2, reader.Observations.Count);
            Assert.Null(reader.ReviewCaseId);
            var reviewer = await workflow.ReadRetainedReviewAsync(Pin, retained.RecordedDigest, true, CancellationToken.None);
            Assert.Equal(caseId, reviewer?.ReviewCaseId);
            engineering.Verify(r => r.ObserveAsync(project, It.Is<CoverageEngineeringSignal>(
                signal => signal.AssessmentId == Pin.AssessmentId && signal.EvidenceArtifactId == Pin.EvidenceArtifactId),
                It.IsAny<CancellationToken>()), Times.Once);
            engineering.Verify(r => r.FindOpenContradictionCaseIdAsync(project, It.IsAny<string>(), "authority",
                Pin.AssessmentId, Pin.EvidenceArtifactId, It.IsAny<CancellationToken>()), Times.Once);
            engineering.VerifyNoOtherCalls();
        }

        public void Dispose()
        {
            spool.Delete(recursive: true);
            artifacts.Delete(recursive: true);
        }
    }

    private static IHostEnvironment Host(string environment)
    {
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(h => h.EnvironmentName).Returns(environment);
        return host.Object;
    }

    private sealed class FrozenClock(DateTimeOffset time) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => time;
    }
}
