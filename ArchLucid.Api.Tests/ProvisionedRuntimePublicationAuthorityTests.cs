using System.Security.Claims;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProvisionedRuntimePublicationAuthorityTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly RuntimeObservationRequest Request = new(
        TenantId, WorkspaceId, ProjectId, "resource-1", "gen-1", "dotnet");

    [Fact]
    public async Task Missing_grant_journals_publish_deny_without_central_decide()
    {
        Mock<ITrustedWorkerIdentity> identities = AuthenticatedWorker();
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(r =>
                r.Action == ProvisionedRuntimePublicationAuthority.PublishAction &&
                !r.Allowed &&
                r.Reason == "publication_grant_missing" &&
                r.CallerKind == ProvisionedRuntimePublicationAuthority.WorkerCallerKind &&
                r.TenantId == TenantId &&
                r.ResourceId == Guid.Empty),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            EmptyConfig(), identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(Request, CancellationToken.None);

        allowed.Should().BeFalse();
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Invalid_request_journals_publish_deny()
    {
        Mock<ITrustedWorkerIdentity> identities = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(r =>
                !r.Allowed && r.Reason == "publication_request_invalid"),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            EmptyConfig(), identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(
            Request with { ResourceId = " " }, CancellationToken.None);

        allowed.Should().BeFalse();
        identities.VerifyNoOtherCalls();
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Successful_publish_journals_allow_after_evidence_read()
    {
        ClaimsPrincipal principal = WorkerPrincipal();
        Mock<ITrustedWorkerIdentity> identities = new();
        identities.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(principal);
        Mock<ICentralAuthorizationDecisions> decisions = new();
        decisions.Setup(x => x.DecideAsync(
                principal,
                It.Is<CentralAuthorizationRequest>(r =>
                    r.Action == "evidence.read" && r.ResourceId == RunId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CentralAuthorizationDecision(true, "authorized"));
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(r =>
                r.Action == ProvisionedRuntimePublicationAuthority.PublishAction &&
                r.Allowed &&
                r.Reason == "explicit_scoped_producer_grant" &&
                r.ResourceId == RunId),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            ProvisionedConfig(), identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(Request, CancellationToken.None);

        allowed.Should().BeTrue();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Grant_revoked_after_evidence_read_does_not_journal_publish_allow()
    {
        ClaimsPrincipal principal = WorkerPrincipal();
        Mock<ITrustedWorkerIdentity> identities = new();
        identities.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(principal);

        Mock<ICentralAuthorizationDecisions> decisions = new();
        decisions.Setup(x => x.DecideAsync(
                principal,
                It.IsAny<CentralAuthorizationRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CentralAuthorizationDecision(true, "authorized"));

        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(r =>
                r.Action == ProvisionedRuntimePublicationAuthority.PublishAction &&
                !r.Allowed &&
                r.Reason == "publication_grant_revoked_or_mismatch" &&
                r.ResourceId == RunId),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // First Grant() succeeds; second Grant() after evidence.read sees publication disabled.
        IConfiguration config = new ConfigurationBuilder()
            .Add(new FlipPublicationAfterFirstGrantSource(ProvisionedValues()))
            .Build();

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            config, identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(Request, CancellationToken.None);

        allowed.Should().BeFalse();
        audit.Verify(x => x.WriteAsync(
            It.Is<CentralAuthorizationAuditRecord>(r => r.Allowed),
            It.IsAny<CancellationToken>()), Times.Never);
        audit.VerifyAll();
    }

    [Fact]
    public async Task Evidence_read_denied_does_not_journal_publish_allow()
    {
        ClaimsPrincipal principal = WorkerPrincipal();
        Mock<ITrustedWorkerIdentity> identities = new();
        identities.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(principal);
        Mock<ICentralAuthorizationDecisions> decisions = new();
        decisions.Setup(x => x.DecideAsync(
                principal,
                It.IsAny<CentralAuthorizationRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CentralAuthorizationDecision.Deny("no_acl"));
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            ProvisionedConfig(), identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(Request, CancellationToken.None);

        allowed.Should().BeFalse();
        audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Unexpected_fault_journals_publish_deny_and_fails_closed()
    {
        Mock<ITrustedWorkerIdentity> identities = new();
        identities.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("identity boom"));
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(r =>
                r.Action == ProvisionedRuntimePublicationAuthority.PublishAction &&
                !r.Allowed &&
                r.Reason == "publication_authority_fault" &&
                r.TenantId == TenantId &&
                r.ResourceId == RunId),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        ProvisionedRuntimePublicationAuthority sut = CreateSut(
            ProvisionedConfig(), identities.Object, decisions.Object, audit.Object);

        bool allowed = await sut.CanPublishAsync(Request, CancellationToken.None);

        allowed.Should().BeFalse();
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    private static ProvisionedRuntimePublicationAuthority CreateSut(
        IConfiguration config,
        ITrustedWorkerIdentity identities,
        ICentralAuthorizationDecisions decisions,
        ICentralAuthorizationAudit audit) =>
        new(
            config,
            identities,
            decisions,
            audit,
            TimeProvider.System,
            NullLogger<ProvisionedRuntimePublicationAuthority>.Instance);

    private static Mock<ITrustedWorkerIdentity> AuthenticatedWorker()
    {
        Mock<ITrustedWorkerIdentity> identities = new();
        identities.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorkerPrincipal());
        return identities;
    }

    private static ClaimsPrincipal WorkerPrincipal()
    {
        ClaimsIdentity identity = new(
            [
                new Claim(ClaimTypes.NameIdentifier, "worker-subject", ClaimValueTypes.String, "worker-issuer"),
            ],
            "trusted-worker");
        return new ClaimsPrincipal(identity);
    }

    private static IConfiguration EmptyConfig() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();

    private static IConfiguration ProvisionedConfig() =>
        new ConfigurationBuilder().AddInMemoryCollection(ProvisionedValues()!).Build();

    private static Dictionary<string, string?> ProvisionedValues()
    {
        string prefix = "SecureNow:RuntimeTelemetry:Scopes:" + RuntimeTelemetryProvisioning.ScopeKey(Request);
        return new Dictionary<string, string?>
        {
            ["SecureNow:RuntimeTelemetry:Enabled"] = "true",
            [prefix + ":Publication:Enabled"] = "true",
            [prefix + ":Publication:Subject"] = "worker-subject",
            [prefix + ":Publication:Issuer"] = "worker-issuer",
            [prefix + ":EvidenceRunId"] = RunId.ToString("D"),
        };
    }

    /// <summary>
    /// First Publication:Enabled read returns true; later reads return false so the post-DecideAsync
    /// grant re-check fails without journaling a publish allow.
    /// </summary>
    private sealed class FlipPublicationAfterFirstGrantSource(Dictionary<string, string?> seed) : IConfigurationSource
    {
        public IConfigurationProvider Build(IConfigurationBuilder builder) =>
            new FlipPublicationAfterFirstGrantProvider(seed);
    }

    private sealed class FlipPublicationAfterFirstGrantProvider : ConfigurationProvider
    {
        private int _publicationEnabledReads;

        public FlipPublicationAfterFirstGrantProvider(Dictionary<string, string?> seed)
        {
            foreach (KeyValuePair<string, string?> pair in seed)
                Data[pair.Key] = pair.Value;
        }

        public override bool TryGet(string key, out string? value)
        {
            if (key.EndsWith(":Publication:Enabled", StringComparison.Ordinal))
            {
                _publicationEnabledReads++;
                value = _publicationEnabledReads <= 1 ? "true" : "false";
                return true;
            }

            return base.TryGet(key, out value);
        }
    }
}
