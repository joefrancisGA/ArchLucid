using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Api.Tests.InfraEvidence;

public sealed partial class Fnd122RemediationInstanceTimingAdvisoryHttpTests
{
    [Fact]
    public async Task Mounted_reviewed_rollout_holds_step_two_at_the_cutoff_and_preserves_step_one_readback()
    {
        using SpoolFixture spool = new(Project);
        using ReviewedRollout rollout = new(spool);
        // This action-level window intentionally still permits the later requests.
        spool.Publish(await spool.RehearseAsync());
        var clock = new TestClock(rollout.Cutoff.AddTicks(-1));
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddConfiguration(spool.Configuration)
                .AddConfiguration(rollout.Configuration));
            builder.ConfigureTestServices(services => rollout.Register(services, clock));
        });

        foreach (var (at, expectedWindow, ready) in new[]
        {
            (rollout.NextStart.AddTicks(-1), "Outside", false),
            (rollout.NextStart, "Open", true),
            (rollout.Cutoff.AddTicks(-1), "Open", true),
            (rollout.Cutoff, "Outside", false),
            (rollout.Cutoff.AddTicks(1), "Outside", false),
        })
        {
            clock.UtcNow = at;
            // The same instance-detail handler projects step two even when inspecting completed step one.
            using var response = await ReadDetailAsync(factory, host, rollout.Completed.InstanceId, Project, rollout.ReaderId);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var detail = Assert.IsType<RemediationInstanceDetail>(
                await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions));
            var advisory = Assert.IsType<RemediationTimingAdvisory>(detail.TimingAdvisory);
            Assert.Contains("step-2", advisory.Recommendation);
            Assert.Equal(!ready, advisory.Recommendation.StartsWith("Do not start", StringComparison.Ordinal));
            Assert.Equal(expectedWindow, advisory.Window);
            Assert.Equal("Current", advisory.Rollback);
            Assert.Equal(ready, advisory.TimingAndRollbackReady);
            Assert.Equal(RemediationInstanceStatus.Verified, detail.Instance.Status);
            Assert.Equal(rollout.VerifiedSnapshotId, detail.Instance.VerificationSnapshotId);
            Assert.Equal("current", detail.DeploymentProof?.State);
            Assert.Equal(ReviewedRollout.Digest, detail.DeploymentProof?.VerifiedArtifactSha256);
            Assert.Contains(detail.Evidence, row => row.Phase == RemediationEvidencePhase.Verify);

            var next = await ReadNextAsync();
            Assert.Equal(advisory, next);
        }

        async Task<RemediationTimingAdvisory> ReadNextAsync()
        {
            using var response = await ReadDetailAsync(factory, host, spool.InstanceId, Project, rollout.ReaderId);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return Assert.IsType<RemediationTimingAdvisory>(
                (await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions))?.TimingAdvisory);
        }

        clock.UtcNow = rollout.Cutoff.AddTicks(-1);
        Assert.True((await ReadNextAsync()).TimingAndRollbackReady);
        rollout.NextApprovalAvailable = false;
        var missingApproval = await ReadNextAsync();
        Assert.Contains("step-2", missingApproval.Recommendation);
        Assert.Equal("Unverified", missingApproval.Window);
        Assert.False(missingApproval.TimingAndRollbackReady);
        rollout.NextApprovalAvailable = true;

        rollout.PolicyChanged = true;
        var changedPolicy = await ReadNextAsync();
        Assert.Equal("Unverified", changedPolicy.Window);
        Assert.False(changedPolicy.TimingAndRollbackReady);
        rollout.PolicyChanged = false;

        rollout.NextReadFails = true;
        using (var response = await ReadDetailAsync(factory, host, rollout.Completed.InstanceId, Project, rollout.ReaderId))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var detail = Assert.IsType<RemediationInstanceDetail>(
                await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions));
            Assert.False(Assert.IsType<RemediationTimingAdvisory>(detail.TimingAdvisory).TimingAndRollbackReady);
            Assert.Equal("current", detail.DeploymentProof?.State);
        }
        rollout.NextReadFails = false;

        File.Delete(rollout.ProofPath);
        var missingPlan = await ReadNextAsync();
        Assert.Equal("Unverified", missingPlan.Window);
        Assert.False(missingPlan.TimingAndRollbackReady);
    }

    private sealed class ReviewedRollout : IDisposable
    {
        internal static readonly string Digest = new('a', 64);
        private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Tenant, Workspace, Project);
        private const string Subscription = "rollout-verification";
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("fnd122-reviewed-rollout-");
        private readonly VersionedOperationalSafetyPolicy policy;
        private readonly RemediationInstanceRecord next;
        private readonly RemediationEvidenceRecord completedApproval;
        private readonly RemediationEvidenceRecord nextApproval;

        internal Guid ReaderId { get; } = Guid.NewGuid();
        internal Guid VerifiedSnapshotId { get; } = Guid.NewGuid();
        internal DateTimeOffset NextStart { get; } = Now.AddSeconds(-30);
        internal DateTimeOffset Cutoff { get; } = Now.AddSeconds(30);
        internal RemediationInstanceRecord Completed { get; }
        internal IConfiguration Configuration { get; }
        internal string ProofPath { get; }
        internal bool NextApprovalAvailable { get; set; } = true;
        internal bool PolicyChanged { get; set; }
        internal bool NextReadFails { get; set; }

        internal ReviewedRollout(SpoolFixture spool)
        {
            using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var snapshot = ProjectSnapshotScopeKey.Create(Scope, Guid.NewGuid());
            var source = new OperationalDependencySnapshot(OperationalDependencySource.ArchitectureGraph,
                snapshot.SnapshotId, "inventory-revision", Now.AddHours(-1).UtcDateTime);
            var context = new OperationalContinuityContext(new(Tenant, Workspace, Project), source,
                "orders", "staging", Now.AddHours(-1), Now.AddMinutes(-10));
            var step1 = new Step("step-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), []);
            var step2 = new Step("step-2", spool.InstanceId, Guid.NewGuid(), spool.PatternVersionId, spool.TargetId, [step1.Id]);
            Stage StageFor(string id, OperationalPolicyWindow window, Step step) =>
                new(id, window, [step], new(Digest, "Checks pass", "Checks fail"), new(RecoveryKind.Rollback, Digest, "Restore baseline", 60));
            var first = StageFor("canary", new(Now.AddMinutes(-4), Now.AddMinutes(-2)), step1);
            var second = StageFor("rollout", new(NextStart, Cutoff), step2);
            policy = new(Guid.NewGuid(), new(MaximumCriticalOutages: 0, MaintenanceWindows: [first.Window, second.Window]));
            var effective = OperationalSafetyPolicyRules.Resolve(context.Scope, context.ServiceId, policy, null);
            var plan = new Plan(Guid.NewGuid(), snapshot, context.Environment, "plan-owner", source, [context.ServiceId], [first, second]);
            string planHash = Assert.IsType<string>(DescribePlan(plan));
            Receipt ReceiptFor(EvidenceKind kind, string? stageId = null) =>
                new(kind, stageId, snapshot, planHash, Digest, Now.AddMinutes(-9), Now.AddMinutes(10), EvidenceState.Established);
            var impact = new OperationalContinuityScenarioResult([],
                [new("orders", "Orders", "Critical", "available", "available", "unchanged", "fixture-inventory")],
                0, 0, "no additional critical outage", "restore orders");
            var dossier = new Dossier(plan,
                [ReceiptFor(EvidenceKind.Dependencies), ReceiptFor(EvidenceKind.ModeledImpact),
                    ReceiptFor(EvidenceKind.OwnerConstraints), ReceiptFor(EvidenceKind.OperatingConditions),
                    ReceiptFor(EvidenceKind.Checkpoint, first.Id), ReceiptFor(EvidenceKind.Recovery, first.Id),
                    ReceiptFor(EvidenceKind.Checkpoint, second.Id), ReceiptFor(EvidenceKind.Recovery, second.Id)],
                [new(first.Id, context, effective, impact, true, new()), new(second.Id, context, effective, impact, true, new())]);
            var pin = Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier));
            var approved = Now.AddMinutes(-6);
            Assert.Equal(first.Window.FromUtc, Evaluate(pin, dossier, approved).ReviewBeforeUtc);

            (Completed, completedApproval) = Bind(step1, completed: true);
            (next, nextApproval) = Bind(step2, completed: false);

            var attestation = new ReviewedOperationalPlanAttestation(SignedReviewedOperationalPlanSource.Purpose, 1,
                Now.AddMinutes(-8), Now.AddMinutes(10), pin, dossier, [new($"jwt:{Tenant:D}:{ReaderId:D}", OperationalPlanReviewIntent.Inspect)]);
            string scopeKey = $"Scopes:{Tenant:N}:{Workspace:N}:{Project:N}";
            string section = SignedReviewedOperationalPlanSource.Section;
            Configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = root.FullName,
                [section + ":" + scopeKey + ":Enabled"] = "true",
                [section + ":" + scopeKey + ":KeyId"] = "fnd122-reviewed",
                [section + ":" + scopeKey + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();
            string directory = Path.Combine(root.FullName, Tenant.ToString("N"), Workspace.ToString("N"), Project.ToString("N"));
            Directory.CreateDirectory(directory);
            ProofPath = Path.Combine(directory, plan.Id.ToString("N") + SignedReviewedOperationalPlanSource.FileSuffix);
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(attestation, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            File.WriteAllBytes(ProofPath, JsonSerializer.SerializeToUtf8Bytes(
                new OperationalRouteEvidenceEnvelope("fnd122-reviewed", payload, signature)));

            (RemediationInstanceRecord, RemediationEvidenceRecord) Bind(Step step, bool completed)
            {
                var marker = new OperationalPlanReviewBinding.Marker(plan.Id, pin.PlanSha256, pin.DossierSha256, step.Id, first.Window.FromUtc);
                var preflight = OperationalPlanReviewBinding.Attach("""{"passed":true}""", marker)!;
                var row = new RemediationInstanceRecord
                {
                    InstanceId = step.InstanceId, TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project,
                    FindingId = step.FindingId, CloudResourceId = step.ResourceId,
                    PatternId = Guid.NewGuid(), PatternVersionId = step.PatternVersionId, FrozenPatternVersion = "1.0.0",
                    PatternKey = "fnd122.rollout", Status = completed ? RemediationInstanceStatus.Verified : RemediationInstanceStatus.Approved,
                    PathNarrativeJson = RemediationPathNarrativeJson.Serialize(new() { RecommendedChange = spool.Recommendation }),
                    PreflightSnapshotId = snapshot.SnapshotId, PreflightResultJson = preflight,
                    CreatedByActorKey = "creator", ApprovedByActorKey = "reviewer", ApprovedUtc = approved.UtcDateTime,
                    VerifiedUtc = completed ? Now.AddMinutes(-3).UtcDateTime : null,
                    VerificationSnapshotId = completed ? VerifiedSnapshotId : null,
                    VerificationResultJson = completed ? JsonSerializer.Serialize(new
                    {
                        passed = true, verificationSnapshotId = VerifiedSnapshotId, verifiedDeploymentArtifactSha256 = Digest,
                    }) : null,
                };
                var proof = new OperationalPlanReviewBinding.ExecutionApprovalProof("1.0.0", "remediation-instance-approval-provenance",
                    row.InstanceId, Tenant, Workspace, Project, row.FindingId, row.PatternId, row.PatternVersionId,
                    row.FrozenPatternVersion, snapshot.SnapshotId, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(preflight))),
                    "reviewer", new(marker, null));
                return (row, new()
                {
                    EvidenceId = Guid.NewGuid(), InstanceId = row.InstanceId, TenantId = Tenant,
                    Phase = RemediationEvidencePhase.Approval, ActorKey = "reviewer", CreatedUtc = approved.UtcDateTime,
                    PayloadJson = JsonSerializer.Serialize(proof, AuditJsonSerializationOptions.Instance),
                });
            }
        }

        internal void Register(IServiceCollection services, TestClock clock)
        {
            var tenants = new Mock<ITenantRepository>();
            tenants.Setup(r => r.GetByIdAsync(Tenant, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantRecord { Id = Tenant, Tier = TenantTier.Standard });
            var instances = new Mock<IProjectScopedRemediationInstanceRepository>(MockBehavior.Strict);
            instances.Setup(r => r.TryGetByIdInScopeAsync(Scope, Completed.InstanceId, It.IsAny<CancellationToken>())).ReturnsAsync(Completed);
            instances.Setup(r => r.TryGetByIdInScopeAsync(Scope, next.InstanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => NextReadFails ? throw new InvalidOperationException("Timing fixture is unavailable.") : next);
            instances.Setup(r => r.ListEvidenceByInstanceInScopeAsync(Scope, Completed.InstanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([completedApproval, new RemediationEvidenceRecord
                {
                    EvidenceId = Guid.NewGuid(), InstanceId = Completed.InstanceId, TenantId = Tenant,
                    Phase = RemediationEvidencePhase.Verify, PayloadJson = Completed.VerificationResultJson!,
                    CreatedUtc = Completed.VerifiedUtc!.Value,
                }]);
            instances.Setup(r => r.ListEvidenceByInstanceInScopeAsync(Scope, next.InstanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => NextApprovalAvailable ? [nextApproval] : []);
            var settings = new Mock<ITenantSettingsRepository>(MockBehavior.Strict);
            settings.Setup(r => r.ReadOperationalSafetySettingsAsync(Tenant, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new TenantOperationalSafetySettingValues(OperationalSafetyPolicyCodec.Encode(PolicyChanged
                    ? new VersionedOperationalSafetyPolicy(Guid.NewGuid(), policy.Policy with { MaximumCriticalOutages = 1 })
                    : policy), null));

            var inventory = new Mock<IAzureInventorySnapshotRepository>(MockBehavior.Strict);
            var capture = new AzureInventorySnapshotRecord
            {
                TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project, SnapshotId = VerifiedSnapshotId,
                CapturedUtc = Completed.VerifiedUtc, SubscriptionId = Subscription, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            };
            Guid resourceRowId = Guid.NewGuid();
            inventory.Setup(r => r.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s => s.ToProjectScopeKey() == Scope),
                VerifiedSnapshotId, It.IsAny<CancellationToken>())).ReturnsAsync(capture);
            inventory.Setup(r => r.ListSnapshotsAsync(It.Is<ScopeContext>(s => s.ToProjectScopeKey() == Scope), 1, 2, Subscription,
                It.IsAny<CancellationToken>())).ReturnsAsync((new AzureInventorySnapshotRecord[] { capture }, 1));
            inventory.Setup(r => r.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                    It.Is<ScopeContext>(s => s.ToProjectScopeKey() == Scope), VerifiedSnapshotId,
                    It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == Completed.CloudResourceId), It.IsAny<CancellationToken>()))
                .ReturnsAsync((new AzureInventoryResourceRecord[]
                {
                    new() { TenantId = Tenant, SnapshotId = VerifiedSnapshotId, CloudResourceId = Completed.CloudResourceId!.Value,
                        ResourceRowId = resourceRowId, SubscriptionId = Subscription },
                }, new AzureInventoryResourcePropertyReadModel[]
                {
                    new() { ResourceRowId = resourceRowId, PropertyKey = AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty,
                        PropertyValue = Digest },
                }));
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(tenants.Object);
            services.AddSingleton(instances.Object);
            services.AddSingleton(settings.Object);
            services.AddSingleton(inventory.Object);
        }

        public void Dispose() => root.Delete(recursive: true);
    }
}
