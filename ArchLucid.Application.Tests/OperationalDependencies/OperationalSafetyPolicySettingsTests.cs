using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Tenancy;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OperationalSafetyPolicySettingsTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 18, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Maximum_bounded_policy_round_trips_in_the_existing_setting_column()
    {
        var windows = Enumerable.Range(0, 4).Select(i => new OperationalPolicyWindow(At.AddHours(i * 4), At.AddHours(i * 4 + 2))).ToArray();
        var version = new VersionedOperationalSafetyPolicy(Guid.NewGuid(),
            new(true, 0, 9999, 60, windows, windows, OperationalRiskBand.Low, 2, true, false, true));
        string encoded = OperationalSafetyPolicyCodec.Encode(version);
        Assert.True(encoded.Length <= TenantSettingsSchemaLimits.SettingValueMaxLength);
        var restored = OperationalSafetyPolicyCodec.Decode(encoded);
        Assert.NotNull(restored);
        Assert.Equal(version.Revision, restored.Revision);
        Assert.Equal(encoded, OperationalSafetyPolicyCodec.Encode(restored));
        Assert.Null(OperationalSafetyPolicyCodec.Decode(encoded.Replace("\"v\":1", "\"v\":999", StringComparison.Ordinal)));
        Assert.Null(OperationalSafetyPolicyCodec.Decode("{\"not-a-policy\":true}"));
    }

    [Fact]
    public async Task Authoritative_read_uses_only_the_authenticated_tenant_and_opaque_exact_project_service_keys()
    {
        var f = new Fixture();
        var layer = new VersionedOperationalSafetyPolicy(Guid.NewGuid(), new(MaximumCriticalOutages: 0));
        f.Repo.Setup(r => r.ReadOperationalSafetySettingsAsync(f.Scope.TenantId, It.IsAny<string>(),
            It.Is<string?>(key => key != null && key.StartsWith(TenantSettingKeys.OperationalSafetyPolicyPrefix, StringComparison.Ordinal)), f.Ct))
            .ReturnsAsync(new TenantOperationalSafetySettingValues(null, OperationalSafetyPolicyCodec.Encode(layer)));

        var view = await f.Settings.ReadAsync("arm:/sensitive-synthetic-name", f.Ct);
        Assert.Equal(layer.Revision.ToString("N"), view.ExpectedRevision);
        Assert.Equal(0, view.Effective.Effective.MaximumCriticalOutages);
        var invocation = Assert.Single(f.Repo.Invocations);
        Assert.DoesNotContain("synthetic-name", Assert.IsType<string>(invocation.Arguments[2]), StringComparison.Ordinal);
        Assert.NotEqual(invocation.Arguments[1], invocation.Arguments[2]);

        foreach (var foreign in new[]
        {
            f.Scope with { TenantId = Guid.NewGuid() }, f.Scope with { WorkspaceId = Guid.NewGuid() },
            f.Scope with { ProjectId = Guid.NewGuid() },
        })
        {
            var context = new OperationalContinuityContext(foreign, new(OperationalDependencySource.AzureInventory, Guid.NewGuid(),
                "1", At.UtcDateTime), "arm:/sensitive-synthetic-name", "staging", At, At.AddHours(1));
            await Assert.ThrowsAsync<InvalidOperationException>(() => f.Settings.PinAsync(context, f.Ct));
        }
        Assert.Single(f.Repo.Invocations);
    }

    [Fact]
    public async Task Invalid_override_and_stale_revision_never_open_a_transaction()
    {
        var f = new Fixture();
        var invalid = await f.Settings.ReplaceAsync(null, "none", new(MaximumCriticalOutages: -1), "actor", f.Ct);
        Assert.Equal(OperationalSafetySettingsWriteStatus.Invalid, invalid.Status);
        f.Repo.VerifyNoOtherCalls();

        f.SetupEmpty();
        var stale = await f.Settings.ReplaceAsync(null, "older-head", new(MaximumCriticalOutages: 0), "actor", f.Ct);
        Assert.Equal(OperationalSafetySettingsWriteStatus.Outdated, stale.Status);
        f.Units.VerifyNoOtherCalls();
        f.Audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Losing_a_concurrent_update_cannot_audit_or_commit_a_policy_that_did_not_win()
    {
        var f = new Fixture();
        f.SetupEmpty();
        f.SetupTransaction([]);
        f.Repo.Setup(r => r.TryReplaceOperationalSafetySettingAsync(f.Scope.TenantId, It.IsAny<string>(),
            null, It.IsAny<string>(), f.Unit.Object, f.Ct)).ReturnsAsync(false);

        var stale = await f.Settings.ReplaceAsync(null, "none", new(MaximumCriticalOutages: 1), "actor", f.Ct);
        Assert.Equal(OperationalSafetySettingsWriteStatus.Outdated, stale.Status);
        f.Audit.VerifyNoOtherCalls();
        f.Unit.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Policy_write_and_required_audit_share_one_transaction_before_commit(bool auditSucceeds)
    {
        var f = new Fixture();
        f.SetupEmpty();
        List<string> steps = [];
        f.SetupTransaction(steps);
        f.Repo.Setup(r => r.TryReplaceOperationalSafetySettingAsync(f.Scope.TenantId, It.IsAny<string>(),
            null, It.IsAny<string>(), f.Unit.Object, f.Ct)).Returns((Guid _, string _, string? _, string value,
            IArchLucidUnitOfWork _, CancellationToken _) =>
        {
            Assert.Equal(0, OperationalSafetyPolicyCodec.Decode(value)!.Policy.MaximumCriticalOutages);
            steps.Add("write");
            return Task.FromResult(true);
        });
        f.Audit.Setup(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.OperationalSafetyPolicyUpdated
            && e.TenantId == f.Scope.TenantId && e.ProjectId == f.Scope.ProjectId && e.ActorUserId == "actor"),
            f.Unit.Object, f.Ct)).Returns(() =>
        {
            steps.Add("audit");
            return auditSucceeds ? Task.CompletedTask : Task.FromException(new InvalidOperationException("injected audit failure"));
        });

        if (auditSucceeds)
        {
            var update = await f.Settings.ReplaceAsync(null, "none", new(MaximumCriticalOutages: 0), "actor", f.Ct);
            Assert.Equal(OperationalSafetySettingsWriteStatus.Saved, update.Status);
            Assert.Equal(new[] { "write", "audit", "commit" }, steps);
        }
        else
        {
            await Assert.ThrowsAsync<DurableAuditWriteFailedException>(() =>
                f.Settings.ReplaceAsync(null, "none", new(MaximumCriticalOutages: 0), "actor", f.Ct));
            Assert.Equal(new[] { "write", "audit" }, steps);
            f.Unit.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        f.Unit.Verify(u => u.DisposeAsync(), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Continuity_report_uses_the_scoped_settings_only_for_a_matching_signed_scenario(bool configureLimit)
    {
        var f = new Fixture();
        var source = new OperationalDependencySnapshot(OperationalDependencySource.ArchitectureGraph, Guid.NewGuid(), "1", At.UtcDateTime);
        var graph = new OperationalDependencyGraph(f.Scope, source,
            [new("svc", "Service", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
                new("identity", "Identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard)],
            [new("svc", "identity", OperationalDependencyKind.Identity, new(),
                new(source, "fixture-grant", "uses-identity", ProvenanceKind.ObservedFact, null))]);
        var request = OperationalDependencyCoverageRequest.TryCreate("svc", "staging", At, At.AddHours(1), null)!;
        var coverage = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, f.Ct)!.Assessment!;
        var context = new OperationalContinuityContext(f.Scope, source, "svc", "staging", At, At.AddHours(1));
        var receipt = new OperationalContinuityReceipt(context, At.AddMinutes(2), At.AddMinutes(10), true,
            [new("svc", OperationalAvailability.Available, "service"), new("identity", OperationalAvailability.Available, "identity")],
            [new("svc", "identity-requirement",
                [new("fixture-grant", "svc", "identity", OperationalContinuityChangeKind.IdentityGrant, "grant", false)],
                true, false, false, "group")], null);
        var changes = new[] { new OperationalContinuityChange(OperationalContinuityChangeKind.IdentityGrant, "svc", "fixture-grant", "grant") };
        var evidence = new Mock<IOperationalContinuityEvidenceSource>(MockBehavior.Strict);
        evidence.Setup(e => e.ReadAsync(context, f.Ct)).ReturnsAsync((OperationalContinuityScenarioPackage?)null);
        var preview = new OperationalContinuityPreviewReader(evidence.Object, new FixedClock(At.AddMinutes(3)), f.Settings);
        Assert.Same(coverage, await preview.AppendAsync(graph, request, coverage, f.Ct));
        f.Repo.VerifyNoOtherCalls();

        evidence.Setup(e => e.ReadAsync(context, f.Ct)).ReturnsAsync(new OperationalContinuityScenarioPackage(receipt, changes));
        VersionedOperationalSafetyPolicy? revision = configureLimit
            ? new(Guid.NewGuid(), new(MaximumCriticalOutages: 0))
            : null;
        string? stored = revision is null ? null : OperationalSafetyPolicyCodec.Encode(revision);
        f.Repo.Setup(r => r.ReadOperationalSafetySettingsAsync(f.Scope.TenantId, It.IsAny<string>(), It.IsAny<string>(), f.Ct))
            .ReturnsAsync(new TenantOperationalSafetySettingValues(stored, null));
        var result = await preview.AppendAsync(graph, request, coverage, f.Ct);
        Assert.Contains("new-modeled-outage", result.DiagramMermaid, StringComparison.Ordinal);
        var expectedPin = OperationalSafetyPolicyRules.Resolve(f.Scope, context.ServiceId, revision, null);
        Assert.Contains($"Effective policy pin: `{expectedPin.Pin}`", result.ReportMarkdown, StringComparison.Ordinal);
        const string jsonFence = "```json";
        var replay = result.ReportMarkdown.IndexOf("Pinned policy values for replay", StringComparison.Ordinal);
        Assert.True(replay >= 0, "The report must identify its policy replay block.");
        var start = result.ReportMarkdown.IndexOf(jsonFence, replay, StringComparison.Ordinal);
        Assert.True(start >= 0, "The report must include its effective policy values for replay.");
        start += jsonFence.Length;
        var end = result.ReportMarkdown.IndexOf("```", start, StringComparison.Ordinal);
        Assert.True(end > start, "The policy replay block must be closed.");
        var pinned = System.Text.Json.JsonSerializer.Deserialize<PinnedOperationalSafetyPolicy>(
            result.ReportMarkdown[start..end].Trim(),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(pinned);
        Assert.Equal(revision?.Revision, pinned.ProjectRevision);
        Assert.Null(pinned.ServiceRevision);
        Assert.Equal(revision?.Policy.MaximumCriticalOutages, pinned.Effective.MaximumCriticalOutages);
        Assert.True(OperationalSafetyPolicyRules.Matches(pinned, context));
        Assert.Contains(configureLimit ? "modeled-lower-bound-exceeds-outage-limit" : "no-outage-objective-configured",
            result.ReportMarkdown, StringComparison.Ordinal);
        Assert.Same(coverage.Classes, result.Classes);
    }

    private sealed class FixedClock(DateTimeOffset value) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => value;
    }

    private sealed class Fixture
    {
        public readonly Mock<ITenantSettingsRepository> Repo = new(MockBehavior.Strict);
        public readonly Mock<IAuditService> Audit = new(MockBehavior.Strict);
        public readonly Mock<IArchLucidUnitOfWorkFactory> Units = new(MockBehavior.Strict);
        public readonly Mock<IArchLucidUnitOfWork> Unit = new(MockBehavior.Strict);
        public readonly OperationalDependencyScope Scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        public CancellationToken Ct => CancellationToken.None;
        public OperationalSafetyPolicySettings Settings { get; }

        public Fixture()
        {
            var provider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
            provider.Setup(c => c.GetCurrentScope()).Returns(new ScopeContext
            {
                TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
            });
            Settings = new(Repo.Object, provider.Object, Units.Object, Audit.Object,
                NullLogger<OperationalSafetyPolicySettings>.Instance);
        }

        public void SetupEmpty() => Repo.Setup(r => r.ReadOperationalSafetySettingsAsync(Scope.TenantId, It.IsAny<string>(),
            null, Ct)).ReturnsAsync(new TenantOperationalSafetySettingValues(null, null));

        public void SetupTransaction(List<string> steps)
        {
            Units.Setup(u => u.CreateAsync(Ct)).ReturnsAsync(Unit.Object);
            Unit.Setup(u => u.SupportsExternalTransaction).Returns(true);
            Unit.Setup(u => u.CommitAsync(Ct)).Returns(() => { steps.Add("commit"); return Task.CompletedTask; });
            Unit.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        }
    }
}
