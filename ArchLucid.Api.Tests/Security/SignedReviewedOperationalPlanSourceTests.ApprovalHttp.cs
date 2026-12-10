using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Application.InfraEvidence.RemediationPatterns;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Tenancy;
using ArchLucid.TestSupport;

using Asp.Versioning;


using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

using Xunit;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed partial class SignedReviewedOperationalPlanSourceTests
{
    private const string ScenarioCurrent = "current";
    private const string ScenarioWithdrawnAfterAudit = "withdrawn-after-audit";
    private const string ScenarioExpiredAfterAudit = "expired-after-audit";
    private const string ScenarioExpiredBeforeReview = "expired-before-review";
    private const string ScenarioPlanOwner = "plan-owner";
    private const string ScenarioReviewWindowExpiredAtApprove = "review-window-expired-at-approve";
    private const string ScenarioDossierChangedDuringReview = "dossier-changed-during-review";
    [Theory]
    [InlineData(ScenarioCurrent)]
    [InlineData(ScenarioWithdrawnAfterAudit)]
    [InlineData(ScenarioExpiredAfterAudit)]
    [InlineData(ScenarioExpiredBeforeReview)]
    [InlineData(ScenarioPlanOwner)]
    [InlineData(ScenarioReviewWindowExpiredAtApprove)]
    [InlineData(ScenarioDossierChangedDuringReview)]
    public Task Approval_route_commits_only_a_current_independent_signed_review(string scenario) =>
        RunApprovalScenarioAsync(scenario);

    internal static async Task RunApprovalScenarioAsync(string scenario,
        IProjectScopedRemediationInstanceRepository? sqlInstances = null, IAuditRepository? auditRows = null,
        Func<RemediationInstanceRecord, Task>? seedSql = null)
    {
        using Fixture fixture = new();
        var proof = fixture.Proof with
        {
            Grants =
            [
                .. fixture.Proof.Grants,
                new(fixture.Owner, OperationalPlanReviewIntent.Prepare),
                new(fixture.Owner, OperationalPlanReviewIntent.Approve),
                new(fixture.Reviewer, OperationalPlanReviewIntent.Inspect),
            ],
        };
        fixture.Publish(proof);

        ScopeContext scope = new()
        {
            TenantId = fixture.Scope.TenantId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            ProjectId = fixture.Scope.ProjectId,
        };
        var plan = proof.Dossier.Plan;
        var step = Assert.Single(Assert.Single(plan.Stages).Steps);
        var storage = new ApprovalStorage(fixture, scope, scenario);

        if (sqlInstances is not null)
        {
            Assert.NotNull(auditRows);
            Assert.NotNull(seedSql);
            await seedSql(storage.Record);
        }

        IProjectScopedRemediationInstanceRepository instances = sqlInstances ?? storage.Instances.Object;
        async Task<RemediationInstanceRecord> ReadAsync(CancellationToken ct = default)
        {
            var row = await instances.TryGetByIdInScopeAsync(fixture.Scope, step.InstanceId, ct);
            Assert.NotNull(row);
            return row;
        }
        Task<IReadOnlyList<RemediationEvidenceRecord>> ReceiptsAsync(CancellationToken ct = default) =>
            instances.ListEvidenceByInstanceInScopeAsync(fixture.Scope, step.InstanceId, ct);

        List<string> outcomes = [];
        string? approvalIntentActor = null;
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(async (AuditEvent row, CancellationToken ct) =>
            {
                ct.ThrowIfCancellationRequested();

                if (row.EventType != AuditEventTypes.RemediationOperationalPlanReviewDecision)
                    return;

                if (auditRows is not null)
                    await auditRows.AppendAsync(row, ct);

                Assert.Equal(scope.TenantId, row.TenantId);
                Assert.Equal(scope.WorkspaceId, row.WorkspaceId);
                Assert.Equal(scope.ProjectId, row.ProjectId);
                using var document = JsonDocument.Parse(row.DataJson);
                Assert.Equal(plan.Id, document.RootElement.GetProperty("planId").GetGuid());
                Assert.Equal(step.InstanceId, document.RootElement.GetProperty("instanceId").GetGuid());
                string outcome = document.RootElement.GetProperty("outcome").GetString()!;
                outcomes.Add(outcome);

                if (outcome == "approval-commit-requested")
                {
                    if (auditRows is not null)
                    {
                        var committed = await auditRows.GetByScopeAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, 20, ct);
                        Assert.Contains(committed, entry => entry.EventId == row.EventId);
                    }

                    approvalIntentActor = row.ActorUserId;
                }
            });

        SymmetricSecurityKey signingKey = new(RandomNumberGenerator.GetBytes(32));
        fixture.Http.HttpContext = null;
        await using WebApplication app = BuildApprovalHost(fixture, scope, storage, instances, audit.Object, signingKey);
        await app.StartAsync();
        var service = app.Services.GetRequiredService<RemediationInstanceService>();
        try
        {
            // Preparation is an internal service seam, not a new public endpoint.
            fixture.SetPrincipal(owner: true);
            ((ClaimsIdentity)fixture.Http.HttpContext!.User.Identity!).AddClaim(new(ClaimTypes.Role, ArchLucidRoles.Operator));
            var preparation = await service.PrepareOperationalPlanStepAsync(scope, plan.Id, step.InstanceId, fixture.Owner);
            Assert.True(preparation.Succeeded, string.Join(", ", preparation.Blockers));
        }
        finally
        {
            fixture.Http.HttpContext = null;
        }

        var before = await ReadAsync();
        Assert.NotNull(before.PreflightResultJson);
        Assert.NotNull(before.RowVersion);
        Assert.Empty(await ReceiptsAsync());
        Assert.Equal(new[] { "binding-requested" }, outcomes);
        outcomes.Clear();

        if (scenario == ScenarioExpiredBeforeReview)
            fixture.Clock.Now = proof.ExpiresAt;

        if (scenario == ScenarioWithdrawnAfterAudit)
            File.Delete(fixture.Path);

        if (scenario == ScenarioExpiredAfterAudit)
            fixture.Clock.Now = proof.ExpiresAt;

        if (scenario == ScenarioReviewWindowExpiredAtApprove)
        {
            (bool _, OperationalPlanReviewBinding.Marker? marker) =
                OperationalPlanReviewBinding.Read((await ReadAsync()).PreflightResultJson);
            Assert.NotNull(marker);
            DateTimeOffset expiredAt = marker.ReviewBeforeUtc.AddTicks(1);
            DateTimeOffset attestationExpires = expiredAt.AddMinutes(5);
            DateTimeOffset maxExpires = proof.IssuedAt.Add(SignedReviewedOperationalPlanSource.MaximumValidity).AddTicks(-1);

            if (attestationExpires > maxExpires)
                attestationExpires = maxExpires;

            proof = proof with { ExpiresAt = attestationExpires };
            fixture.Publish(proof);
            fixture.Clock.Now = expiredAt;
        }

        if (scenario == ScenarioDossierChangedDuringReview)
        {
            StageAssessment assessment = Assert.Single(proof.Dossier.Assessments);

            OperationalContinuityScenarioResult? maybeScenarioResult = assessment.Scenario;
            Assert.NotNull(maybeScenarioResult);
            OperationalContinuityScenarioResult scenarioResult = maybeScenarioResult;

            OperationalContinuityScenarioResult rotatedScenario = scenarioResult with
            {
                RecoveryObjective = scenarioResult.RecoveryObjective with { CustomValue = "rotated-during-review-fixture" },
            };
            Dossier rotated = proof.Dossier with
            {
                Assessments = proof.Dossier.Assessments.Select(row =>
                    row.StageId == assessment.StageId ? row with { Scenario = rotatedScenario } : row).ToArray(),
            };
            AuthorityPin rotatedPin = Assert.IsType<AuthorityPin>(PinReviewedDossier(rotated));
            proof = proof with { Dossier = rotated, Pin = rotatedPin };
            fixture.Publish(proof);
        }

        string actor = scenario == ScenarioPlanOwner ? fixture.Owner : fixture.Reviewer;
        using HttpClient client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateApprovalToken(actor, signingKey));
        using HttpResponseMessage response = await client.PostAsync($"/v1/infra-evidence/remediation-instances/{step.InstanceId:D}/approve", null);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var result = JsonDocument.Parse(body);
        var payload = result.RootElement;

        var after = await ReadAsync();

        if (scenario == ScenarioCurrent)
        {
            Assert.True(payload.GetProperty("succeeded").GetBoolean());
            Assert.Equal(fixture.Reviewer, approvalIntentActor);
            Assert.Equal(new[] { "approval-commit-requested" }, outcomes);
            Assert.Equal(RemediationInstanceStatus.Approved, after.Status);
            Assert.Equal(fixture.Reviewer, after.ApprovedByActorKey);
            Assert.Equal(fixture.Now.UtcDateTime, after.ApprovedUtc);
            Assert.Null(after.ExecutionSnapshotId);

            RemediationEvidenceRecord receipt = Assert.Single(await ReceiptsAsync());
            Assert.Equal(RemediationEvidencePhase.Approval, receipt.Phase);
            Assert.Equal(scope.TenantId, receipt.TenantId);
            Assert.Equal(step.InstanceId, receipt.InstanceId);
            Assert.Equal(fixture.Reviewer, receipt.ActorKey);
            Assert.Equal(after.ApprovedUtc, receipt.CreatedUtc);
            using var evidence = JsonDocument.Parse(receipt.PayloadJson);
            var persisted = evidence.RootElement;
            Assert.Equal(scope.WorkspaceId, persisted.GetProperty("workspaceId").GetGuid());
            Assert.Equal(scope.ProjectId, persisted.GetProperty("projectId").GetGuid());
            Assert.Equal(step.FindingId, persisted.GetProperty("findingId").GetGuid());
            Assert.Equal(step.PatternVersionId, persisted.GetProperty("patternVersionId").GetGuid());
            Assert.Equal(plan.Scope.SnapshotId, persisted.GetProperty("preflightSnapshotId").GetGuid());
            Assert.Equal(Convert.ToHexStringLower(before.RowVersion), persisted.GetProperty("expectedRowVersion").GetString());
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(before.PreflightResultJson))),
                persisted.GetProperty("preflightResultSha256").GetString());
            var marker = persisted.GetProperty("operationalReview").GetProperty("marker");
            Assert.Equal(plan.Id, marker.GetProperty("planId").GetGuid());
            Assert.Equal(step.Id, marker.GetProperty("stepId").GetString());
            Assert.Equal(proof.Pin.PlanSha256, marker.GetProperty("planSha256").GetString());
            Assert.Equal(proof.Pin.DossierSha256, marker.GetProperty("dossierSha256").GetString());

            try
            {
                fixture.SetPrincipal();
                var disposition = await service.ReadOperationalPlanDispositionAsync(scope, plan.Id, fixture.Reviewer);
                Assert.Equal(OperationalPlanDispositionKind.ApprovedAdvisoryPlan, disposition.State);
                Assert.False(disposition.AuthorizesExecution);
                Assert.False(disposition.ExecutionObserved);
            }
            finally
            {
                fixture.Http.HttpContext = null;
            }
        }
        else
        {
            // This route represents business blockers as a 200 operation result, not as approval.
            Assert.False(payload.GetProperty("succeeded").GetBoolean());
            string blocker = scenario switch
            {
                ScenarioPlanOwner => "independent-operational-reviewer-and-current-preflight-required",
                ScenarioReviewWindowExpiredAtApprove => "stale_or_future_dependencies_evidence",
                ScenarioDossierChangedDuringReview => "operational-plan-evidence-policy-or-step-changed",
                _ => "operational-plan-or-reviewer-not-authorized",
            };
            Assert.Equal(blocker, Assert.Single(payload.GetProperty("blockers").EnumerateArray()).GetString());
            Assert.Null(approvalIntentActor);
            Assert.Equal(new[] { blocker }, outcomes);

            if (sqlInstances is null)
                Assert.Same(before, after);
            Assert.Equal(before.RowVersion, after.RowVersion);
            Assert.Equal(before.PreflightSnapshotId, after.PreflightSnapshotId);
            Assert.Equal(before.PreflightResultJson, after.PreflightResultJson);
            Assert.Equal(RemediationInstanceStatus.PreflightPassed, after.Status);
            Assert.Null(after.ApprovedByActorKey);
            Assert.Null(after.ApprovedUtc);
            Assert.Empty(await ReceiptsAsync());
        }

        if (scenario == ScenarioWithdrawnAfterAudit)
            Assert.False(File.Exists(fixture.Path));

        if (sqlInstances is null)
            storage.Instances.Verify(r => r.CommitApprovalInScopeAsync(fixture.Scope, It.IsAny<RemediationInstanceMutation>(),
            It.IsAny<RemediationEvidenceRecord>(), It.IsAny<CancellationToken>(), It.IsAny<IDbConnection>(), It.IsAny<IDbTransaction>()),
            scenario == ScenarioCurrent ? Times.Once() : Times.Never());
    }

    private static WebApplication BuildApprovalHost(Fixture fixture, ScopeContext scope, ApprovalStorage storage,
        IProjectScopedRemediationInstanceRepository instances, IAuditService audit, SymmetricSecurityKey key)
    {
        Mock<IScopeContextProvider> scopeProvider = new(MockBehavior.Strict);
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);
        Mock<ITenantRepository> tenants = new(MockBehavior.Strict);
        tenants.Setup(r => r.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });
        Mock<ITenantSettingsRepository> settings = new(MockBehavior.Strict);
        settings.Setup(r => r.ReadOperationalSafetySettingsAsync(scope.TenantId, It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantOperationalSafetySettingValues(OperationalSafetyPolicyCodec.Encode(fixture.Policy), null));

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IHttpContextAccessor>(fixture.Http);
        builder.Services.AddSingleton<IScopeContextProvider>(scopeProvider.Object);
        builder.Services.AddSingleton<IActorContext, HttpActorContext>();
        builder.Services.AddSingleton(tenants.Object);
        builder.Services.AddSingleton<IReviewedOperationalPlanSource>(fixture.Source);
        builder.Services.AddSingleton<IOperationalPlanReviewAuthority, HostOperationalPlanReviewAuthority>();
        builder.Services.AddSingleton(new OperationalSafetyPolicySettings(settings.Object, scopeProvider.Object,
            Mock.Of<IArchLucidUnitOfWorkFactory>(MockBehavior.Strict), audit, NullLogger<OperationalSafetyPolicySettings>.Instance));
        builder.Services.AddSingleton(sp => new RemediationInstanceService(instances,
            Mock.Of<IRemediationPatternMatchRepository>(MockBehavior.Strict), Mock.Of<IRemediationPatternRepository>(MockBehavior.Strict),
            Mock.Of<IOperationalSecurityExceptionRepository>(MockBehavior.Strict), storage.Snapshots.Object,
            Mock.Of<IAdvisoryTerraformRepresentationService>(MockBehavior.Strict), audit,
            Mock.Of<IProjectScopedOperationalSecurityFindingRepository>(),
            Mock.Of<IRemediationPathNarrativeBuilder>(MockBehavior.Strict), Mock.Of<ISecurityEvidencePathRepository>(MockBehavior.Strict),
            Mock.Of<IAuditManualEvidenceRepository>(), Mock.Of<IAuthorityQueryService>(MockBehavior.Strict),
            Mock.Of<IManifestHashService>(MockBehavior.Strict), Mock.Of<IVerifiedRemediationControlAssociationRepository>(MockBehavior.Strict),
            operationalReviewAuthority: sp.GetRequiredService<IOperationalPlanReviewAuthority>(),
            operationalReviewClock: fixture.Clock,
            unitOfWorkFactory: ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory()));
        builder.Services.AddSingleton<IRemediationInstanceService>(sp => sp.GetRequiredService<RemediationInstanceService>());
        builder.Services.AddSingleton(Mock.Of<IRemediationInstanceQueryService>(MockBehavior.Strict));

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new()
            {
                ValidIssuer = "fnd122-approval-test",
                ValidAudience = "fnd122-approval-api",
                IssuerSigningKey = key,

                // Be explicit so the isolated host behaves deterministically and matches production expectations.
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,

                RoleClaimType = "roles",
            };
        });
        builder.Services.AddAuthorization(options =>
        {
            // The route declares production policy names. This isolated host supplies only
            // their fixture role outcomes, leaving plan-specific authorization to the real source.
            options.AddPolicy(ArchLucidPolicies.ReadAuthority, p => p.RequireAuthenticatedUser());
            options.AddPolicy(ArchLucidPolicies.ExecuteAuthority, p => p.RequireRole(ArchLucidRoles.Operator));
        });
        builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("fixed", limiter =>
        {
            limiter.PermitLimit = 10;
            limiter.Window = TimeSpan.FromMinutes(1);
        }));
        builder.Services.AddControllers().ConfigureApplicationPartManager(manager =>
        {
            manager.ApplicationParts.Clear();
            manager.ApplicationParts.Add(new ApprovalControllerPart());
        });
        builder.Services.AddApiVersioning(options => options.ApiVersionReader = new UrlSegmentApiVersionReader()).AddMvc();
        WebApplication app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();
        return app;
    }

    private static string CreateApprovalToken(string actorKey, SymmetricSecurityKey key)
    {
        string[] actor = actorKey.Split(':');
        var token = new JwtSecurityToken("fnd122-approval-test", "fnd122-approval-api",
            [new("tid", actor[1]), new("oid", actor[2]), new("scp", "user_impersonation"), new("roles", ArchLucidRoles.Operator)],
            expires: TimeProvider.System.GetUtcNow().AddMinutes(5).UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class ApprovalControllerPart : ApplicationPart, IApplicationPartTypeProvider
    {
        public override string Name => nameof(ApprovalControllerPart);

        public IEnumerable<TypeInfo> Types => [typeof(RemediationInstancesController).GetTypeInfo()];
    }

    private sealed class ApprovalStorage
    {
        internal Mock<IProjectScopedRemediationInstanceRepository> Instances { get; } = new(MockBehavior.Strict);
        internal Mock<IAzureInventorySnapshotRepository> Snapshots { get; } = new(MockBehavior.Strict);
        internal RemediationInstanceRecord Record { get; private set; }
        internal List<RemediationEvidenceRecord> Receipts { get; } = [];

        internal ApprovalStorage(Fixture fixture, ScopeContext scope, string scenario)
        {
            var plan = fixture.Proof.Dossier.Plan;
            var step = Assert.Single(Assert.Single(plan.Stages).Steps);
            Record = new RemediationInstanceRecord
            {
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                InstanceId = step.InstanceId, FindingId = step.FindingId, PatternId = Guid.NewGuid(),
                PatternVersionId = step.PatternVersionId, CloudResourceId = step.ResourceId,
                PatternKey = "fixture.review", FrozenPatternVersion = "1.0.0", AutomationLevel = RemediationAutomationLevel.Guided,
                Status = RemediationInstanceStatus.PreflightPassed, CreatedByActorKey = fixture.Owner,
                PreflightSnapshotId = plan.Scope.SnapshotId,
                PreflightResultJson = JsonSerializer.Serialize(new { passed = true, targetCloudResourceId = step.ResourceId }),
                CreatedUtc = fixture.Now.UtcDateTime, UpdatedUtc = fixture.Now.UtcDateTime, RowVersion = new byte[8],
            };
            var inventory = new AzureInventorySnapshotRecord
            {
                SnapshotId = plan.Scope.SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId, SubscriptionId = "fixture-subscription", CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                CapturedUtc = fixture.Now.AddHours(-1).UtcDateTime,
            };
            Snapshots.Setup(r => r.TryGetBySnapshotIdAsync(scope, inventory.SnapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inventory);
            Snapshots.Setup(r => r.ListSnapshotsAsync(scope, 1, 1, inventory.SubscriptionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<AzureInventorySnapshotRecord>)new[] { inventory }, 1));

            Instances.Setup(r => r.TryGetByIdInScopeAsync(fixture.Scope, step.InstanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Record);
            Instances.Setup(r => r.UpdateInScopeAsync(fixture.Scope, It.IsAny<RemediationInstanceMutation>(), It.IsAny<CancellationToken>(),
                    It.IsAny<IDbConnection>(), It.IsAny<IDbTransaction>()))
                .Returns((ProjectScopeKey _, RemediationInstanceMutation mutation, CancellationToken ct, IDbConnection? _, IDbTransaction? _) =>
                {
                    ct.ThrowIfCancellationRequested();
                    Assert.Equal(step.InstanceId, mutation.InstanceId);
                    Assert.Equal(Record.RowVersion, mutation.ExpectedRowVersion);
                    Assert.Equal(RemediationInstanceStatus.PreflightPassed, mutation.Status);
                    Record = mutation.ApplyTo(Record, BitConverter.GetBytes(1L));
                    return Task.CompletedTask;
                });
            Instances.Setup(r => r.CommitApprovalInScopeAsync(fixture.Scope, It.IsAny<RemediationInstanceMutation>(),
                    It.IsAny<RemediationEvidenceRecord>(), It.IsAny<CancellationToken>(), It.IsAny<IDbConnection>(), It.IsAny<IDbTransaction>()))
                .Returns((ProjectScopeKey _, RemediationInstanceMutation mutation, RemediationEvidenceRecord receipt, CancellationToken ct, IDbConnection? _, IDbTransaction? _) =>
                {
                    ct.ThrowIfCancellationRequested();
                    Assert.Equal(Record.RowVersion, mutation.ExpectedRowVersion);
                    Assert.Equal(RemediationInstanceStatus.Approved, mutation.Status);
                    Assert.Equal(step.InstanceId, mutation.InstanceId);
                    Assert.Equal(mutation.InstanceId, receipt.InstanceId);
                    Assert.Equal(mutation.ApprovedByActorKey, receipt.ActorKey);
                    Assert.Equal(mutation.ApprovedUtc, receipt.CreatedUtc);
                    Record = mutation.ApplyTo(Record, BitConverter.GetBytes(2L));
                    Receipts.Add(receipt);
                    return Task.CompletedTask;
                });
            Instances.Setup(r => r.ListEvidenceByInstanceInScopeAsync(fixture.Scope, step.InstanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Receipts.ToArray());
        }
    }
}
