using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Api.Tests.Billing;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.TestSupport;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class SecureNowQuestionAnswerReadbackSqlIntegrationTests
{
    private const string QuestionKey = "subscription-ownership@v1";
    private const string AnswerCode = "Yes";
    private const string Reason = "Reviewed in the subscription question queue.";

    [SkippableFact]
    public async Task Code_only_policy_pack_answer_survives_sql_readback_without_answer_text()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(120));
        CancellationToken ct = budget.Token;
        var owner = GreenfieldIntegrationTenantScope.CreateUniqueScope();
        Guid actor = Guid.NewGuid();
        string subscriptionId = Guid.NewGuid().ToString("D");
        await using QuestionFactory factory = new(owner);
        await factory.InitializeAsync();
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, owner, ct);

        Guid snapshotId = await SeedSnapshotAsync(factory.Services, owner, subscriptionId, ct);
        string route = $"/v1/infra-evidence/snapshots/{snapshotId:D}/questions";
        using HttpClient writer = CreateClient(factory, owner, actor);
        SecureNowQuestionResponse open = await ReadQuestionAsync(writer, route, ct);
        Assert.Equal("Open", open.Status);
        Assert.Equal("PolicyPack", open.Source);
        Assert.Equal("Subscription", open.ScopeKind);
        Assert.Equal(snapshotId, open.SnapshotId);
        Assert.Equal(subscriptionId, open.SubscriptionId);
        Assert.Equal(string.Empty, open.ResourceId);
        Assert.Null(open.DispositionId);
        Assert.Contains(AnswerCode, open.AnswerCodes);
        Assert.False(string.IsNullOrWhiteSpace(open.EvidenceFingerprint));

        // Match the browser's code-only wire shape: do not send an answerText field.
        using HttpResponseMessage post = await writer.PostAsJsonAsync(route + "/answer", new
        {
            subscriptionId,
            resourceId = string.Empty,
            questionKey = QuestionKey,
            source = open.Source,
            scopeKind = open.ScopeKind,
            answerCode = $"  {AnswerCode}  ",
            reason = Reason,
            evidenceFingerprint = open.EvidenceFingerprint,
        }, ct);
        SecureNowQuestionDispositionResponse saved =
            await post.ReadJsonForTestAsync<SecureNowQuestionDispositionResponse>(
                IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.NotEqual(Guid.Empty, saved.DispositionId);
        Assert.Equal("Answered", saved.Status);
        Assert.Equal(AnswerCode, saved.AnswerCode);
        Assert.Null(saved.AnswerText);

        // Read independently of the write response and require the real registered SQL repository.
        await using (AsyncServiceScope storage = factory.Services.CreateAsyncScope())
        {
            var repository = Assert.IsType<SqlSecureNowQuestionDispositionRepository>(
                storage.ServiceProvider.GetRequiredService<ISecureNowQuestionDispositionRepository>());
            var row = Assert.IsType<SecureNowQuestionDispositionRecord>(
                await repository.TryGetByIdentityAsync(owner.TenantId, subscriptionId, subscriptionId, QuestionKey, ct));
            Assert.Equal(saved.DispositionId, row.DispositionId);
            Assert.Equal(SecureNowQuestionDispositionStatus.Answered, row.Status);
            Assert.Equal(AnswerCode, row.AnswerCode);
            Assert.Null(row.AnswerText);
            Assert.Equal(Reason, row.Reason);
            Assert.Equal("Answered", Assert.Single(row.AuditEntries).Action);
        }

        using HttpClient reader = CreateClient(factory, owner, actor);
        SecureNowQuestionResponse reloaded = await ReadQuestionAsync(reader, route, ct);
        Assert.Equal(saved.DispositionId, reloaded.DispositionId);
        Assert.Equal("Answered", reloaded.Status);
        Assert.Equal(AnswerCode, reloaded.AnswerCode);
        Assert.Null(reloaded.AnswerText);
        Assert.Equal(Reason, reloaded.Reason);
        Assert.Equal(open.EvidenceFingerprint, reloaded.EvidenceFingerprint);
    }

    private static async Task<SecureNowQuestionResponse> ReadQuestionAsync(HttpClient client, string route, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync(route, ct);
        var questions = await response.ReadJsonForTestAsync<SecureNowQuestionResponse[]>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        return Assert.Single(questions, row => row.QuestionKey == QuestionKey);
    }

    private static HttpClient CreateClient(QuestionFactory factory, GreenfieldIntegrationTenantScope.Scope scope, Guid actor)
    {
        HttpClient client = factory.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(client, scope);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
                File.ReadAllText(factory.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
                JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "SecureNow question fixture", [ArchLucidRoles.Admin], scope.TenantId, scope.WorkspaceId, scope.ProjectId, actor));
        return client;
    }

    private static async Task<Guid> SeedSnapshotAsync(
        IServiceProvider services,
        GreenfieldIntegrationTenantScope.Scope owner,
        string subscriptionId,
        CancellationToken ct)
    {
        await using AsyncServiceScope seed = services.CreateAsyncScope();
        var packages = seed.ServiceProvider.GetRequiredService<IAzureExtractorPackageRepository>();
        var snapshots = seed.ServiceProvider.GetRequiredService<IAzureInventorySnapshotRepository>();
        ScopeContext scope = new() { TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        DateTime now = DateTime.UtcNow;

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            CreatedUtc = now, CollectionTimestampUtc = now, SchemaVersion = 1, SubscriptionId = subscriptionId,
            OriginalFileName = "question-fixture.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4b],
        }, ct);
        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId, PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId, CaptureStatus = AzureInventoryCaptureStatus.Pending, CaptureVersion = "1",
            CapturedUtc = now, CreatedUtc = now, UpdatedUtc = now, SubscriptionId = subscriptionId,
        }, ct);
        await snapshots.MaterializeSnapshotAsync(scope, snapshotId, new AzureInventorySnapshotMaterializeWriteRequest
        {
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            CaptureMethod = AzureInventoryCaptureMethod.CustomerScript,
            SubscriptionId = subscriptionId,
            ResourceCount = 1,
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(), SnapshotId = snapshotId, TenantId = scope.TenantId,
                    SubscriptionId = subscriptionId, ResourceType = "Microsoft.Web/sites",
                    AzureResourceId = $"/subscriptions/{subscriptionId}/resourceGroups/question-fixture/providers/Microsoft.Web/sites/fixture",
                },
            ],
        }, ct);
        return snapshotId;
    }

    private sealed class QuestionFactory(GreenfieldIntegrationTenantScope.Scope owner) : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?> { ["Hosting:Role"] = "Api" };

        protected override void ConfigureEndToEndServices(IServiceCollection services)
        {
            // Supply deterministic policy input only. Keep the actual question compiler, API and storage wiring.
            // The composition root also forwards the Decisioning compatibility port to this registration.
            Mock<ArchLucid.Decisioning.Governance.PolicyPacks.IEffectiveGovernanceLoader> policy = new();
            policy.Setup(loader => loader.LoadEffectiveContentAsync(
                    owner.TenantId, owner.WorkspaceId, owner.ProjectId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PolicyPackContentDocument
                {
                    ElicitationQuestions =
                    [
                        new ElicitationQuestion
                        {
                            QuestionKey = "subscription-ownership",
                            Prompt = "Does this subscription workload have an owner?",
                            Tier = ElicitationQuestionTier.Must,
                            AnswerKind = ElicitationAnswerKind.Bool,
                        },
                    ],
                });
            services.RemoveAll<IEffectiveGovernanceLoader>();
            services.AddSingleton<IEffectiveGovernanceLoader>(policy.Object);
        }
    }
}
