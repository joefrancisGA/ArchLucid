using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Security;
using ArchLucid.Application.Alerts;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Alerts.Delivery;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Tenancy;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Api.Security.SignedMaintenanceShadowEvidenceReader;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowCohort;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SignedMaintenanceShadowEvidenceReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Id(1), Id(2), Id(3));
    private static readonly GovernedMaintenanceShadowCohort.Target Exact = new(Scope, Id(4), "service", Id(5), Id(6), Id(7));

    [Fact]
    public async Task Independent_scoped_signatures_bind_approval_and_exact_deployment()
    {
        using var f = new Fixture();
        f.PublishApproval(f.Approval);
        f.PublishDeployment(f.Deployment);
        var source = Assert.IsType<Source>(await f.ReadAsync());
        Assert.Equal(FindingSeverity.Warning, source.Severity);
        Assert.False(source.Mandatory);
        Assert.True(source.ApprovalsComplete);
        Assert.Equal(Id(8), Assert.Single(source.Approvals).ApprovalReceipt);
        Assert.Equal(Id(11), source.Deployment!.EvidenceReceipt);
        Assert.Equal(Scope, source.Deployment.Scope);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("wrong-alert")]
    [InlineData("wrong-project")]
    [InlineData("wrong-purpose")]
    [InlineData("shared-role-key")]
    [InlineData("mandatory-unspecified")]
    [InlineData("missing-severity")]
    [InlineData("missing-revocation")]
    [InlineData("disabled-approval")]
    [InlineData("incomplete")]
    [InlineData("swapped-signature")]
    public async Task Missing_or_untrusted_approval_cannot_open_shadow_eligibility(string defect)
    {
        using var f = new Fixture();
        var invalid = defect switch
        {
            "expired" => f.Approval with { ExpiresUtc = Now },
            "wrong-alert" => f.Approval with { Binding = f.Binding with { AlertId = Id(80) } },
            "wrong-project" => f.Approval with { Binding = f.Binding with { ProjectId = Id(80) } },
            "wrong-purpose" => f.Approval with { Purpose = DeploymentPurpose },
            "mandatory-unspecified" => f.Approval with { Mandatory = null },
            "incomplete" => f.Approval with { Complete = false },
            _ => f.Approval,
        };
        if (defect == "shared-role-key")
            f.ShareKeys();
        if (defect == "disabled-approval")
            f.DisableApprovals();
        f.PublishApproval(invalid, alternateKey: defect == "swapped-signature",
            omitSeverity: defect == "missing-severity", omitRevoked: defect == "missing-revocation");
        f.PublishDeployment(f.Deployment);
        Assert.Null(await f.ReadAsync());
    }

    [Theory]
    [InlineData("gone")]
    [InlineData("expired")]
    [InlineData("wrong-deployment")]
    [InlineData("wrong-receipt")]
    [InlineData("revoked")]
    public async Task Detached_stale_or_revoked_observation_is_not_reused(string defect)
    {
        using var f = new Fixture();
        f.PublishApproval(defect == "revoked" ? f.Approval with { Approvals = [f.Row with { Revoked = true }] } : f.Approval);
        if (defect != "gone")
        {
            f.PublishDeployment(defect switch
            {
                "expired" => f.Deployment with { ValidUntilUtc = Now },
                "wrong-deployment" => f.Deployment with { DeploymentId = Id(80) },
                "wrong-receipt" => f.Deployment with { ApprovalReceiptId = Id(80) },
                _ => f.Deployment,
            });
        }
        var source = Assert.IsType<Source>(await f.ReadAsync());
        Assert.Null(source.Deployment);
    }

    [Fact]
    public async Task Cohort_rejects_duplicate_or_foreign_targets_before_dependencies_are_called()
    {
        var scopeProvider = Mock.Of<IScopeContextProvider>(s => s.GetCurrentScope() ==
            new ScopeContext { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId });
        var cohort = new GovernedMaintenanceShadowCohort(scopeProvider, null!, null!, null!, null!, null!, new FakeTimeProvider(Now));
        Assert.False((await cohort.RunOnceAsync(Scope, [Exact, Exact], Now, default)).Complete);
        Assert.False((await cohort.RunOnceAsync(Scope, [Exact with { Scope = ProjectScopeKey.Create(Id(9), Id(8), Id(7)) }], Now, default)).Complete);
        Assert.False((await cohort.RunOnceAsync(Scope, [Exact], Now.AddDays(-2), default)).Complete);
    }

    [Theory]
    [InlineData("delivered", true, true)]
    [InlineData("failed", true, false)]
    [InlineData("historical", false, false)]
    [InlineData("foreign-alert", false, false)]
    [InlineData("absent", false, false)]
    public async Task Protected_notice_compares_only_current_ordinary_delivery(string scenario, bool attempted, bool delivered)
    {
        using var f = new Fixture();
        f.PublishApproval(f.Approval);
        f.PublishDeployment(f.Deployment);
        var current = new ScopeContext { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId };
        var scopes = new Mock<IScopeContextProvider>();
        scopes.Setup(x => x.GetCurrentScope()).Returns(current);
        var alerts = new Mock<IAlertRecordRepository>(MockBehavior.Strict);
        alerts.Setup(x => x.GetByIdAsync(current, Exact.Alert, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AlertRecord { AlertId = Exact.Alert, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId, Severity = AlertSeverity.Critical });
        var custody = new Mock<IAuditRepository>(MockBehavior.Strict);
        custody.Setup(x => x.HasCommittedEventAsync(Scope, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        audit.Setup(x => x.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.AlertMaintenanceShadowDecision &&
            e.DataJson.Contains("severity-or-mandatory-bypass")), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var tenantSettings = new Mock<ITenantSettingsRepository>(MockBehavior.Strict);
        tenantSettings.Setup(x => x.ReadOperationalSafetySettingsAsync(Scope.TenantId, It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new TenantOperationalSafetySettingValues(null, null));
        var settings = new OperationalSafetyPolicySettings(tenantSettings.Object, scopes.Object, null!, audit.Object,
            NullLogger<OperationalSafetyPolicySettings>.Instance);
        var journal = new GovernedMaintenanceShadowJournal(custody.Object, audit.Object, scopes.Object);
        var clock = new FakeTimeProvider(Now);
        var review = new GovernedMaintenanceShadowReview(alerts.Object, scopes.Object, journal, clock);
        var ordinary = new Mock<IAlertActionLoopReader>(MockBehavior.Strict);
        ordinary.Setup(x => x.GetAsync(Exact.Alert, current, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AlertActionLoopSnapshot
            {
                AlertId = scenario == "foreign-alert" ? Id(90) : Exact.Alert,
                DeliveryAttempts = scenario == "absent" ? [] : [
                    new AlertDeliveryAttemptSummary
                    {
                        Status = scenario == "failed" ? AlertDeliveryAttemptStatus.Failed : AlertDeliveryAttemptStatus.Succeeded,
                        AttemptedUtc = scenario == "historical" ? Now.AddHours(-1) : Now.AddSeconds(-5),
                    },
                ],
            });
        var cohort = new GovernedMaintenanceShadowCohort(scopes.Object, f.Reader, journal, review, settings, ordinary.Object, clock);
        var pass = await cohort.RunOnceAsync(Scope, [Exact], Now.AddMinutes(-5), default);
        Assert.True(pass.Complete);
        var row = Assert.Single(pass.Rows);
        Assert.True(row.ProtectedNotice);
        Assert.Equal(Disposition.OrdinaryPath, row.Prediction);
        Assert.False(row.ProtectionMismatch);
        Assert.Equal(attempted, row.HasOrdinaryDeliveryAttempt);
        Assert.Equal(delivered, pass.ProtectedOrdinaryDeliveryVerified);
        audit.VerifyAll();
        ordinary.VerifyAll();
    }

    [Fact]
    public async Task Due_or_revoked_ticket_rechecks_even_when_current_deployment_evidence_is_missing()
    {
        using var f = new Fixture();
        f.PublishApproval(f.Approval);
        f.PublishDeployment(f.Deployment);
        var subject = new Subject(Scope, Exact.Alert, Exact.Service, Exact.Resource, Exact.Change, Exact.Revision,
            AlertSeverity.Warning, FindingSeverity.Warning, false);
        var active = Assert.IsType<Source>(await f.ReadAsync());
        var ticket = new Ticket("subject", Id(8), Id(10), f.Row.PolicyPin, Id(11), Now, Now.AddMinutes(2));
        Assert.False(ShouldRecheck(subject, active, ticket, Now));
        Assert.True(ShouldRecheck(subject, active, ticket, ticket.RecheckUtc));
        f.PublishApproval(f.Approval with { Approvals = [f.Row with { Revoked = true }] });
        var revoked = Assert.IsType<Source>(await f.ReadAsync());
        Assert.True(ShouldRecheck(subject, revoked, ticket, Now));
        Assert.True(ShouldRecheck(subject, null, ticket, Now));
    }

    private sealed class Fixture : IDisposable
    {
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("fnd133-signer-");
        private readonly ECDsa approvalKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly ECDsa deploymentKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly IConfigurationRoot configuration;
        private readonly SignedMaintenanceShadowEvidenceReader reader;
        private readonly string key = $"Scopes:{Scope.TenantId:N}:{Scope.WorkspaceId:N}:{Scope.ProjectId:N}";
        private readonly string scopedPath = Path.Combine(Scope.TenantId.ToString("N"), Scope.WorkspaceId.ToString("N"),
            Scope.ProjectId.ToString("N"));
        internal Binding Binding { get; } = new(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, Exact.Alert, Exact.Service,
            Exact.Resource, Exact.Change, Exact.Revision);
        internal ApprovalRow Row { get; } = new(Exact.Change, Exact.Revision, Id(8), Id(9), Id(10),
            "sha256:" + new string('a', 64), Now.AddHours(-1), Now.AddMinutes(-2), Now.AddMinutes(10), true, false);
        internal ApprovalEnvelope Approval => new(ApprovalPurpose, 1, Binding, Now.AddMinutes(-1),
            Now.AddMinutes(4), FindingSeverity.Warning, false, true, [Row]);
        internal DeploymentEnvelope Deployment => new(DeploymentPurpose, 1, Binding, Id(8), Id(10), Id(11),
            Now, Now.AddSeconds(-1), Now.AddMinutes(4), MaintenanceCondition.VerifiedTransitional);

        internal Fixture()
        {
            var configurationBuilder = new ConfigurationBuilder().AddInMemoryCollection();
            configuration = configurationBuilder.Build();
            Connect(ApprovalSection, "approval", approvalKey);
            Connect(DeploymentSection, "deployment", deploymentKey);
            reader = new(configuration, new FakeTimeProvider(Now));
        }

        private void Connect(string section, string name, ECDsa signer)
        {
            string path = Path.Combine(root.FullName, name);
            Directory.CreateDirectory(Path.Combine(path, scopedPath));
            configuration[$"{section}:SpoolRoot"] = path;
            configuration[$"{section}:Enabled"] = "true";
            configuration[$"{section}:{key}:Enabled"] = "true";
            configuration[$"{section}:{key}:KeyId"] = name;
            configuration[$"{section}:{key}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());
        }

        internal void ShareKeys() => configuration[$"{DeploymentSection}:{key}:PublicKeyBase64"] =
            configuration[$"{ApprovalSection}:{key}:PublicKeyBase64"];
        internal void DisableApprovals() => configuration[$"{ApprovalSection}:{key}:Enabled"] = "false";
        internal SignedMaintenanceShadowEvidenceReader Reader => reader;
        internal Task<Source?> ReadAsync() => reader.ReadAsync(Exact, default);
        internal void PublishApproval(ApprovalEnvelope value, bool alternateKey = false, bool omitSeverity = false,
            bool omitRevoked = false)
        {
            JsonNode payload = JsonSerializer.SerializeToNode(value)!;
            if (omitSeverity)
                payload.AsObject().Remove(nameof(ApprovalEnvelope.Severity));
            if (omitRevoked)
                payload[nameof(ApprovalEnvelope.Approvals)]![0]!.AsObject().Remove(nameof(ApprovalRow.Revoked));
            Publish("approval", ApprovalSuffix, payload, alternateKey ? deploymentKey : approvalKey);
        }
        internal void PublishDeployment(DeploymentEnvelope value) => Publish("deployment", DeploymentSuffix, value, deploymentKey);

        private void Publish<T>(string name, string suffix, T evidence, ECDsa signer)
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(evidence);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            File.WriteAllBytes(Path.Combine(root.FullName, name, scopedPath, $"{Exact.Alert:N}{suffix}"),
                JsonSerializer.SerializeToUtf8Bytes(new { KeyId = name, Payload = payload, Signature = signature }));
        }

        public void Dispose()
        {
            approvalKey.Dispose();
            deploymentKey.Dispose();
            root.Delete(recursive: true);
        }
    }

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}
