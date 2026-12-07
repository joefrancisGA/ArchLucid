using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed partial class SignedReviewedOperationalPlanSourceTests
{
    [Theory]
    [InlineData("wrong-signature")]
    [InlineData("wrong-purpose")]
    [InlineData("observer-key")]
    [InlineData("wrong-project")]
    [InlineData("wrong-plan")]
    [InlineData("changed-dossier")]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("long-validity")]
    [InlineData("no-grant")]
    [InlineData("wrong-action")]
    [InlineData("grant-for-another-human")]
    [InlineData("different-actor")]
    [InlineData("no-delegated-identity")]
    [InlineData("workload")]
    [InlineData("emergency")]
    [InlineData("disabled")]
    public async Task Signed_plan_is_fail_closed_at_the_host_reader(string variant)
    {
        using Fixture f = new();
        ReviewedOperationalPlanAttestation proof = variant switch
        {
            "wrong-purpose" => f.Proof with { Purpose = "archlucid.operational-continuity-scenario" },
            "wrong-project" => f.Proof with { Pin = f.Proof.Pin with
            {
                Scope = ProjectSnapshotScopeKey.Create(
                    ProjectScopeKey.Create(f.Scope.TenantId, f.Scope.WorkspaceId, Guid.NewGuid()), f.Proof.Pin.Scope.SnapshotId),
            } },
            "wrong-plan" => f.Proof with { Pin = f.Proof.Pin with { PlanId = Guid.NewGuid() } },
            "changed-dossier" => f.Proof with { Dossier = f.Proof.Dossier with { Receipts = [] } },
            "expired" => f.Proof with { ExpiresAt = f.Now },
            "future" => f.Proof with { IssuedAt = f.Now.AddSeconds(1) },
            "long-validity" => f.Proof with { ExpiresAt = f.Now.AddHours(1) },
            "no-grant" => f.Proof with { Grants = [] },
            "wrong-action" => f.Proof with { Grants = [new(f.Reviewer, OperationalPlanReviewIntent.Inspect)] },
            "grant-for-another-human" => f.Proof with
            {
                Grants = [new($"jwt:{Guid.NewGuid():D}:{Guid.NewGuid():D}", OperationalPlanReviewIntent.Approve)],
            },
            _ => f.Proof,
        };

        if (variant == "observer-key")
            f.Configuration["SecureNow:OperationalContinuityEvidence:" + f.ConfigurationScope + ":PublicKeyBase64"] =
                f.Configuration[SignedReviewedOperationalPlanSource.Section + ":" + f.ConfigurationScope + ":PublicKeyBase64"];
        if (variant == "disabled")
            f.Configuration[SignedReviewedOperationalPlanSource.Section + ":" + f.ConfigurationScope + ":Enabled"] = "false";
        if (variant == "no-delegated-identity")
            f.SetPrincipal(delegated: false);
        if (variant == "workload")
            f.SetPrincipal(workload: true);

        f.Publish(proof, variant == "wrong-signature");
        string actor = variant == "different-actor" ? $"jwt:{Guid.NewGuid():D}:{Guid.NewGuid():D}" : f.Reviewer;
        var intent = variant == "emergency" ? OperationalPlanReviewIntent.EmergencyApprove : OperationalPlanReviewIntent.Approve;
        EmergencyOperationalReview? emergency = variant == "emergency" ? new("incident", new string('D', 64)) : null;

        Assert.Null(await f.Source.ReadForActorAsync(f.Scope, f.PlanId, actor, intent, emergency, CancellationToken.None));
    }

    [Fact]
    public async Task Provisioned_current_dossier_reaches_existing_host_review_and_its_removal_withdraws_authority()
    {
        using Fixture f = new();
        f.Publish(f.Proof);
        var authority = CreateStagingHost(f);

        var review = await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.NotNull(review);
        Assert.Equal(f.Proof.Pin, review.Pin);
        var advisory = Evaluate(review.Pin, review.Dossier, f.Now);
        Assert.Equal(State.ReadyForHumanReview, advisory.State);
        Assert.False(advisory.AuthorizesExecution);

        File.Delete(f.Path);
        Assert.Null(await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None));
    }

    [Fact]
    public async Task Staging_owner_and_reviewer_use_separate_grants_and_recovery_expiry_holds_the_same_signed_plan()
    {
        using Fixture f = new();
        DateTimeOffset recoveryExpiry = f.Now.AddMinutes(2);
        var dossier = f.Proof.Dossier with
        {
            Receipts = f.Proof.Dossier.Receipts.Select(receipt => receipt.Kind == EvidenceKind.Recovery
                ? receipt with { ExpiresUtc = recoveryExpiry }
                : receipt).ToArray(),
        };
        var pin = Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier));
        f.Publish(f.Proof with
        {
            Dossier = dossier,
            Pin = pin,
            Grants = [new(f.Owner, OperationalPlanReviewIntent.Prepare), new(f.Reviewer, OperationalPlanReviewIntent.Approve)],
        });

        var authority = CreateStagingHost(f);
        f.SetPrincipal(owner: true);
        Assert.NotEqual(f.Owner, f.Reviewer);
        Assert.Equal(f.Owner, dossier.Plan.PreparedByActorKey);
        var prepared = await authority.ResolveAsync(f.Scope, f.PlanId, f.Owner, OperationalPlanReviewIntent.Prepare,
            null, CancellationToken.None);
        Assert.NotNull(prepared);
        Assert.Equal(pin, prepared.Pin);
        Assert.Null(await authority.ResolveAsync(f.Scope, f.PlanId, f.Owner, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None));

        f.SetPrincipal();
        Assert.Null(await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Prepare,
            null, CancellationToken.None));
        var current = await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.NotNull(current);
        var ready = Evaluate(current.Pin, current.Dossier, f.Now);
        Assert.Equal(State.ReadyForHumanReview, ready.State);
        Assert.Equal(recoveryExpiry, ready.ReviewBeforeUtc);
        Assert.False(ready.AuthorizesExecution);

        // Leave the original signed bytes and reviewer grant in place. Only recovery evidence expires.
        f.Clock.Now = recoveryExpiry;
        var stale = await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.NotNull(stale);
        Assert.Equal(pin, stale.Pin);
        var held = Evaluate(stale.Pin, stale.Dossier, f.Now);
        Assert.Equal(State.CandidateAdvice, held.State);
        Assert.Contains(held.Issues, issue => issue.Code == "stale_or_future_recovery_evidence");
        Assert.False(held.AuthorizesExecution);

        File.Delete(f.Path);
        Assert.Null(await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_planning_window_cannot_override_the_current_project_freeze(bool overlapsFreeze)
    {
        using Fixture f = new();
        var original = f.Proof.Dossier;
        var stage = Assert.Single(original.Plan.Stages);
        var assessment = Assert.Single(original.Assessments);
        // A later portion of the common maintenance window is still usable. The
        // evaluator has to reject this exact proposed stage, not an empty schedule.
        var projectPolicy = f.Policy with
        {
            Policy = f.Policy.Policy with
            {
                MaintenanceWindows = [new(f.Now.AddHours(1), f.Now.AddHours(4))],
                ChangeFreezes = [overlapsFreeze
                    ? new(f.Now.AddMinutes(90), f.Now.AddMinutes(105))
                    : new(f.Now.AddHours(3), f.Now.AddHours(4))],
                MinimumAvailableOperators = 2,
            },
        };
        var servicePolicy = new VersionedOperationalSafetyPolicy(Guid.NewGuid(), new(
            MaintenanceWindows: [new(f.Now.AddHours(1), f.Now.AddHours(4))],
            PreferStaffedWindow: true,
            RequireRollbackEvidence: false));
        var effective = OperationalSafetyPolicyRules.Resolve(
            assessment.Context.Scope, assessment.Context.ServiceId, projectPolicy, servicePolicy);
        var dossier = original with
        {
            Assessments = [assessment with
            {
                Policy = effective,
                // The signed planner's input is distinct from the earlier topology observation window.
                Facts = assessment.Facts with { ProposedWindow = stage.Window, AvailableOperators = 2 },
            }],
        };
        var pin = Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier));
        Assert.Equal(f.Proof.Pin.PlanSha256, pin.PlanSha256);
        f.Publish(f.Proof with { Pin = pin, Dossier = dossier });

        var authority = CreateStagingHost(f, projectPolicy, servicePolicy);
        var reviewed = await authority.ResolveAsync(f.Scope, f.PlanId, f.Reviewer, OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.NotNull(reviewed);
        Assert.Equal(pin, reviewed.Pin);
        var advisory = Evaluate(reviewed.Pin, reviewed.Dossier, f.Now);
        Assert.False(advisory.AuthorizesExecution);
        if (overlapsFreeze)
        {
            Assert.Equal(State.CandidateAdvice, advisory.State);
            Assert.Null(advisory.ReviewBeforeUtc);
            Assert.Contains(advisory.Issues, issue => issue.Code == "change-window_violated"
                && issue.StageId == stage.Id && issue.ServiceId == assessment.Context.ServiceId
                && issue.RequiredDiscovery == "outside-maintenance-or-overlaps-freeze");
        }
        else
        {
            Assert.Equal(State.ReadyForHumanReview, advisory.State);
            Assert.Empty(advisory.Issues);
        }
    }

    private static HostOperationalPlanReviewAuthority CreateStagingHost(Fixture f,
        VersionedOperationalSafetyPolicy? projectPolicy = null, VersionedOperationalSafetyPolicy? servicePolicy = null)
    {
        var scopeProvider = new Mock<IScopeContextProvider>();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = f.Scope.TenantId, WorkspaceId = f.Scope.WorkspaceId, ProjectId = f.Scope.ProjectId,
        });
        var authorization = new Mock<IAuthorizationService>();
        authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(),
            new EvidenceReadResource(f.Scope.TenantId, f.Scope.WorkspaceId, f.Scope.ProjectId, f.PlanId),
            ArchLucidPolicies.ExecuteAuthority)).ReturnsAsync(AuthorizationResult.Success());
        var settingsRepository = new Mock<ITenantSettingsRepository>();
        settingsRepository.Setup(r => r.ReadOperationalSafetySettingsAsync(f.Scope.TenantId, It.IsAny<string>(),
            It.IsAny<string?>(), CancellationToken.None))
            .ReturnsAsync(new TenantOperationalSafetySettingValues(OperationalSafetyPolicyCodec.Encode(projectPolicy ?? f.Policy),
                servicePolicy is null ? null : OperationalSafetyPolicyCodec.Encode(servicePolicy)));
        var settings = new OperationalSafetyPolicySettings(settingsRepository.Object, scopeProvider.Object,
            Mock.Of<IArchLucidUnitOfWorkFactory>(), Mock.Of<ArchLucid.Core.Audit.IAuditService>(),
            NullLogger<OperationalSafetyPolicySettings>.Instance);
        return new HostOperationalPlanReviewAuthority(f.Http, scopeProvider.Object, new HttpActorContext(f.Http),
            authorization.Object, settings, f.Source);
    }

    [Fact]
    public async Task A_validly_signed_dossier_with_a_missing_receipt_still_only_provides_candidate_advice()
    {
        using Fixture f = new();
        var incomplete = f.Proof.Dossier with
        {
            Receipts = f.Proof.Dossier.Receipts.Where(receipt => receipt.Kind != EvidenceKind.Recovery).ToArray(),
        };
        var pin = Assert.IsType<AuthorityPin>(PinReviewedDossier(incomplete));
        f.Publish(f.Proof with { Pin = pin, Dossier = incomplete });

        var retained = await f.Source.ReadForActorAsync(f.Scope, f.PlanId, f.Reviewer,
            OperationalPlanReviewIntent.Approve, null, CancellationToken.None);
        Assert.NotNull(retained);
        var advisory = Evaluate(retained.Pin, retained.Dossier, f.Now);
        Assert.Equal(State.CandidateAdvice, advisory.State);
        Assert.Contains(advisory.Issues, issue => issue.Code == "required_recovery_evidence_missing");
        Assert.False(advisory.AuthorizesExecution);
    }

    [Fact]
    public async Task Unprovisioned_source_denies_and_keeps_cancellation_observable()
    {
        using Fixture f = new();
        Assert.Null(await f.Source.ReadForActorAsync(f.Scope, f.PlanId, f.Reviewer,
            OperationalPlanReviewIntent.Approve, null, CancellationToken.None));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Source.ReadForActorAsync(f.Scope, f.PlanId,
            f.Reviewer, OperationalPlanReviewIntent.Approve, null, cancellation.Token));
    }

    private sealed class Fixture : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("fnd122-reviewed-plan-");
        private readonly ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly Guid identityTenant = Guid.NewGuid();
        private readonly Guid identityObject = Guid.NewGuid();
        private readonly Guid ownerObject = Guid.NewGuid();
        internal StagingClock Clock { get; } = new(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
        internal DateTimeOffset Now => Clock.GetUtcNow();
        internal ProjectScopeKey Scope { get; } = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        internal Guid PlanId { get; } = Guid.NewGuid();
        internal string Reviewer => $"jwt:{identityTenant:D}:{identityObject:D}";
        internal string Owner => $"jwt:{identityTenant:D}:{ownerObject:D}";
        internal string ConfigurationScope => $"Scopes:{Scope.TenantId:N}:{Scope.WorkspaceId:N}:{Scope.ProjectId:N}";
        internal string Path { get; }
        internal HttpContextAccessor Http { get; } = new();
        internal IConfiguration Configuration { get; }
        internal ReviewedOperationalPlanAttestation Proof { get; }
        internal SignedReviewedOperationalPlanSource Source { get; }
        internal VersionedOperationalSafetyPolicy Policy { get; } = new(Guid.NewGuid(), new(MaximumCriticalOutages: 0));

        internal Fixture()
        {
            SetPrincipal();
            string section = SignedReviewedOperationalPlanSource.Section;
            Configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = directory.FullName,
                [section + ":" + ConfigurationScope + ":Enabled"] = "true",
                [section + ":" + ConfigurationScope + ":KeyId"] = "fixture-key",
                [section + ":" + ConfigurationScope + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();
            string scopeDirectory = System.IO.Path.Combine(directory.FullName, Scope.TenantId.ToString("N"),
                Scope.WorkspaceId.ToString("N"), Scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(scopeDirectory);
            Path = System.IO.Path.Combine(scopeDirectory, PlanId.ToString("N") + SignedReviewedOperationalPlanSource.FileSuffix);

            var snapshot = ProjectSnapshotScopeKey.Create(Scope, Guid.NewGuid());
            var dependencies = new OperationalDependencySnapshot(OperationalDependencySource.ArchitectureGraph,
                snapshot.SnapshotId, "inventory-revision", Now.AddHours(-1).UtcDateTime);
            var context = new OperationalContinuityContext(new(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId),
                dependencies, "orders", "staging", Now.AddHours(-1), Now);
            var effective = OperationalSafetyPolicyRules.Resolve(context.Scope, context.ServiceId, Policy, null);
            var hash = new string('A', 64);
            var stage = new Stage("stage", new(Now.AddHours(1), Now.AddHours(2)),
                [new("step", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), [])],
                new(hash, "Checks pass", "Checks fail"), new(RecoveryKind.Rollback, hash, "Restore baseline", 60));
            var plan = new Plan(PlanId, snapshot, context.Environment, Owner,
                context.Source, [context.ServiceId], [stage]);
            string planHash = Assert.IsType<string>(DescribePlan(plan));
            Receipt ReceiptFor(EvidenceKind kind, string? stageId = null) =>
                new(kind, stageId, snapshot, planHash, hash, Now.AddMinutes(-5), Now.AddMinutes(20), EvidenceState.Established);
            var impact = new OperationalContinuityScenarioResult([],
                [new("orders", "Orders", "Critical", "available", "available", "unchanged", "fixture-inventory")],
                0, 0, "no additional critical outage", "restore orders");
            var dossier = new Dossier(plan,
                [ReceiptFor(EvidenceKind.Dependencies), ReceiptFor(EvidenceKind.ModeledImpact),
                    ReceiptFor(EvidenceKind.OwnerConstraints), ReceiptFor(EvidenceKind.OperatingConditions),
                    ReceiptFor(EvidenceKind.Checkpoint, stage.Id), ReceiptFor(EvidenceKind.Recovery, stage.Id)],
                [new StageAssessment(stage.Id, context, effective, impact, true, new())]);
            Proof = new(SignedReviewedOperationalPlanSource.Purpose, 1, Now.AddMinutes(-2), Now.AddMinutes(10),
                Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier)), dossier,
                [new(Reviewer, OperationalPlanReviewIntent.Approve)]);
            Source = new(Configuration, Http, Clock);
        }

        internal void SetPrincipal(bool delegated = true, bool workload = false, bool owner = false)
        {
            List<Claim> claims = [new("tid", identityTenant.ToString("D")), new("oid", (owner ? ownerObject : identityObject).ToString("D"))];
            if (delegated)
                claims.Add(new("scp", "user_impersonation"));
            if (workload)
                claims.Add(new("idtyp", "app"));
            Http.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "fixture")) };
        }

        internal void Publish(ReviewedOperationalPlanAttestation proof, bool badSignature = false)
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            if (badSignature)
                signature[0] ^= 1;
            File.WriteAllBytes(Path, JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("fixture-key", payload, signature)));
        }

        public void Dispose()
        {
            Http.HttpContext = null;
            signer.Dispose();
            directory.Delete(recursive: true);
        }
    }

    private sealed class StagingClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
