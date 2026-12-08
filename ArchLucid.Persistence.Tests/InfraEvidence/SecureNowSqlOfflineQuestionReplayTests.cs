using System.Data;
using System.IO.Compression;
using System.Text;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Application.InfraEvidence.OperatorInferredConnections;
using ArchLucid.Application.InfraEvidence.SecureNowQuestionDispositions;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.Resolution;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Scoping;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

/// <summary>
/// SQL-backed, strictly offline integration of existing SecureNow materialization and
/// question generation. No Azure client, HTTP client or production database is used by
/// the test; the SQL fixture owns the already-migrated test catalog.
/// This does not claim policy-pack, persisted-inference or path-engine replay.
/// </summary>
[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SecureNowSqlOfflineQuestionReplayTests(SqlServerPersistenceFixture fixture)
{
    private const string SubscriptionOwnershipQuestionKey = "subscription-ownership@v1";
    private const string SubscriptionOwnershipAnswerCode = "Yes";
    private const string SubscriptionOwnershipReason = "Reviewed in the subscription question queue.";
    private const string SubscriptionOwnershipDismissReason =
        "Not applicable for this lab subscription.";

    [SkippableFact]
    public async Task Real_sql_materialization_reproduces_native_zip_questions_and_isolates_scope()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CreatedUtc = createdUtc,
            SchemaVersion = 2,
            ScriptVersion = "securenow-offline-test",
            CollectionTimestampUtc = createdUtc,
            SubscriptionId = subscriptionId,
            OriginalFileName = "offline-test.zip",
            ManifestJson = "{}",
            PackageBytes = zip,
        }, CancellationToken.None);

        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = packageId,
            SubscriptionId = subscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Pending,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        }, CancellationToken.None);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        AzureInventorySnapshotMaterializeResult result =
            await materializer.TryMaterializePackageAsync(
                scope, snapshotId, packageId, zip,
                AzureInventoryCaptureMethod.CustomerScript,
                "securenow-offline-test");

        result.Succeeded.Should().BeTrue(result.ErrorMessage);
        result.ResourceCount.Should().Be(1);
        noPathRunner.Verify(x => x.OnSnapshotMaterializedAsync(
            It.Is<ScopeContext>(actual =>
                actual.TenantId == scope.TenantId &&
                actual.WorkspaceId == scope.WorkspaceId &&
                actual.ProjectId == scope.ProjectId),
            snapshotId,
            subscriptionId,
            It.IsAny<CancellationToken>()), Times.Once);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            Mock.Of<IAuditService>());

        IReadOnlyList<SecureNowQuestionRecord> actual =
            await service.ListQuestionsAsync(scope, snapshotId);

        // Same production ZIP reader + candidate builder + compiler, but without SQL.
        SecureNowOfflineQuestionReplayResult offline =
            SecureNowOfflineQuestionReplay.Replay(zip);

        actual.Should().ContainSingle();
        offline.Questions.Should().ContainSingle();
        actual.Select(q => (q.QuestionKey, q.ResourceId, q.EvidenceFingerprint))
            .Should().Equal(offline.Questions.Select(
                q => (q.QuestionKey, q.ResourceId, q.EvidenceFingerprint)));

        AzureInventorySnapshotDetailReadModel? canonical =
            await snapshots.TryGetCanonicalSnapshotDetailAsync(scope, snapshotId);
        canonical.Should().NotBeNull();
        canonical!.Resources.Should().ContainSingle(
            resource => resource.AzureResourceId == armId.ToLowerInvariant());

        ScopeContext otherProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };
        ScopeContext otherWorkspace = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = Guid.NewGuid(),
            ProjectId = scope.ProjectId,
        };
        ScopeContext otherTenant = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

        foreach (ScopeContext foreign in new[] { otherProject, otherWorkspace, otherTenant })
        {
            (await snapshots.TryGetCanonicalSnapshotDetailAsync(foreign, snapshotId))
                .Should().BeNull("offline replay must not cross project, workspace or tenant boundaries");
            (await service.ListQuestionsAsync(foreign, snapshotId))
                .Should().BeEmpty("a foreign scope cannot generate the original question queue");
        }
    }

    [SkippableFact]
    public async Task Sql_multi_snapshot_corpus_blocks_foreign_scope_from_both_question_queues()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<Guid> MaterializeSnapshotAsync(string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);
            materializeResult.ResourceCount.Should().Be(1);

            return snapshotId;
        }

        Guid firstSnapshotId = await MaterializeSnapshotAsync("app-lab-one");
        Guid secondSnapshotId = await MaterializeSnapshotAsync("app-lab-two");

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            Mock.Of<IAuditService>());

        IReadOnlyList<SecureNowQuestionRecord> firstQueue =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> secondQueue =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        firstQueue.Should().ContainSingle();
        secondQueue.Should().ContainSingle();
        firstQueue[0].EvidenceFingerprint.Should().NotBe(secondQueue[0].EvidenceFingerprint);

        ScopeContext foreignProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };

        foreach (Guid snapshotId in new[] { firstSnapshotId, secondSnapshotId })
        {
            (await snapshots.TryGetCanonicalSnapshotDetailAsync(foreignProject, snapshotId))
                .Should()
                .BeNull("multi-snapshot corpus rows must not leak across project scope");

            (await service.ListQuestionsAsync(foreignProject, snapshotId))
                .Should()
                .BeEmpty("a foreign project cannot compile either snapshot question queue");
        }
    }

[SkippableFact]
    public async Task Sql_multi_snapshot_pack_dismiss_matches_before_and_after_question_counts()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<Guid> MaterializeSnapshotAsync(string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return snapshotId;
        }

        Guid firstSnapshotId = await MaterializeSnapshotAsync("app-lab-one");
        Guid secondSnapshotId = await MaterializeSnapshotAsync("app-lab-two");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> beforeFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> beforeSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedOpenQuestionCount = 2;
        beforeFirst.Should().HaveCount(expectedOpenQuestionCount);
        beforeSecond.Should().HaveCount(expectedOpenQuestionCount);
        beforeFirst.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        beforeSecond.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);

        SecureNowQuestionRecord packQuestion = beforeFirst
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;

        SecureNowQuestionDispositionMutationResult dismissed = await service.IgnoreAsync(
            scope,
            firstSnapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = subscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = null,
                AnswerText = null,
                Reason = SubscriptionOwnershipDismissReason,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        dismissed.Succeeded.Should().BeTrue(dismissed.ErrorMessage);

        IReadOnlyList<SecureNowQuestionRecord> afterFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> afterSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedAfterDismissCount = expectedOpenQuestionCount - 1;
        afterFirst.Should().HaveCount(expectedAfterDismissCount);
        afterSecond.Should().HaveCount(expectedAfterDismissCount);
        afterFirst.Should().NotContain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        afterSecond.Should().NotContain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
    }

[SkippableFact]
    public async Task Sql_multi_subscription_pack_answer_on_one_subscription_leaves_other_subscription_open()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string firstSubscriptionId = Guid.NewGuid().ToString("D");
        string secondSubscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<(Guid SnapshotId, string SubscriptionId)> MaterializeSubscriptionSnapshotAsync(
            string subscriptionId,
            string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return (snapshotId, subscriptionId);
        }

        (Guid firstSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            firstSubscriptionId,
            "app-lab-alpha");
        (Guid secondSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            secondSubscriptionId,
            "app-lab-beta");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> secondBefore =
            await service.ListQuestionsAsync(scope, secondSnapshotId);
        SecureNowQuestionRecord secondPack = secondBefore
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        secondPack.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        secondPack.SubscriptionId.Should().Be(secondSubscriptionId);

        IReadOnlyList<SecureNowQuestionRecord> firstBefore =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        SecureNowQuestionRecord firstPack = firstBefore
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;

        SecureNowQuestionDispositionMutationResult answered = await service.AnswerAsync(
            scope,
            firstSnapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = firstSubscriptionId,
                ResourceId = string.Empty,
                QuestionKey = firstPack.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = SubscriptionOwnershipAnswerCode,
                AnswerText = null,
                Reason = SubscriptionOwnershipReason,
                EvidenceFingerprint = firstPack.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        answered.Succeeded.Should().BeTrue(answered.ErrorMessage);

        SecureNowQuestionDispositionRecord? firstRow = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            firstSubscriptionId,
            firstSubscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        firstRow.Should().NotBeNull();
        firstRow!.Status.Should().Be(SecureNowQuestionDispositionStatus.Answered);

        SecureNowQuestionDispositionRecord? foreignSubscriptionRow = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            secondSubscriptionId,
            secondSubscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        foreignSubscriptionRow.Should().BeNull("pack dispositions must not leak across subscription ids");

        IReadOnlyList<SecureNowQuestionRecord> secondAfter =
            await service.ListQuestionsAsync(scope, secondSnapshotId);
        SecureNowQuestionRecord secondPackAfter = secondAfter
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        secondPackAfter.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        secondPackAfter.AnswerCode.Should().BeNull();

        ScopeContext foreignTenant = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };
        ScopeContext foreignProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };

        (await dispositions.TryGetByIdentityAsync(
                foreignTenant.TenantId,
                firstSubscriptionId,
                firstSubscriptionId,
                SubscriptionOwnershipQuestionKey,
                CancellationToken.None))
            .Should()
            .BeNull("answered pack disposition rows must not cross tenant boundaries");

        (await service.ListQuestionsAsync(foreignTenant, firstSnapshotId))
            .Should()
            .BeEmpty("a foreign tenant cannot compile the answered subscription queue");
        (await service.ListQuestionsAsync(foreignTenant, secondSnapshotId))
            .Should()
            .BeEmpty("a foreign tenant cannot compile the sibling subscription queue");

        (await service.ListQuestionsAsync(foreignProject, secondSnapshotId))
            .Should()
            .BeEmpty("a foreign project cannot compile the open second-subscription queue");
    }

    [SkippableFact]
    public async Task Sql_multi_subscription_pack_answer_matches_before_and_after_question_counts()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string firstSubscriptionId = Guid.NewGuid().ToString("D");
        string secondSubscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<(Guid SnapshotId, string SubscriptionId)> MaterializeSubscriptionSnapshotAsync(
            string subscriptionId,
            string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return (snapshotId, subscriptionId);
        }

        (Guid firstSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            firstSubscriptionId,
            "app-lab-alpha");
        (Guid secondSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            secondSubscriptionId,
            "app-lab-beta");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> beforeFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> beforeSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedOpenQuestionCount = 2;
        beforeFirst.Should().HaveCount(expectedOpenQuestionCount);
        beforeSecond.Should().HaveCount(expectedOpenQuestionCount);
        beforeFirst.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        beforeSecond.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);

        SecureNowQuestionRecord packQuestion = beforeFirst
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;

        SecureNowQuestionDispositionMutationResult answered = await service.AnswerAsync(
            scope,
            firstSnapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = firstSubscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = SubscriptionOwnershipAnswerCode,
                AnswerText = null,
                Reason = SubscriptionOwnershipReason,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        answered.Succeeded.Should().BeTrue(answered.ErrorMessage);

        IReadOnlyList<SecureNowQuestionRecord> afterFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> afterSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedAnsweredSubscriptionCount = expectedOpenQuestionCount - 1;
        afterFirst.Should().HaveCount(expectedAnsweredSubscriptionCount);
        afterSecond.Should().HaveCount(expectedOpenQuestionCount);
        afterFirst.Should().NotContain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        afterSecond.Should().ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
    }

    [SkippableFact]
    public async Task Sql_multi_subscription_pack_dismiss_matches_before_and_after_question_counts()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string firstSubscriptionId = Guid.NewGuid().ToString("D");
        string secondSubscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<(Guid SnapshotId, string SubscriptionId)> MaterializeSubscriptionSnapshotAsync(
            string subscriptionId,
            string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return (snapshotId, subscriptionId);
        }

        (Guid firstSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            firstSubscriptionId,
            "app-lab-alpha");
        (Guid secondSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            secondSubscriptionId,
            "app-lab-beta");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> beforeFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> beforeSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedOpenQuestionCount = 2;
        beforeFirst.Should().HaveCount(expectedOpenQuestionCount);
        beforeSecond.Should().HaveCount(expectedOpenQuestionCount);
        beforeFirst.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        beforeSecond.Should().Contain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);

        SecureNowQuestionRecord packQuestion = beforeFirst
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;

        SecureNowQuestionDispositionMutationResult dismissed = await service.IgnoreAsync(
            scope,
            firstSnapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = firstSubscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = null,
                AnswerText = null,
                Reason = SubscriptionOwnershipDismissReason,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        dismissed.Succeeded.Should().BeTrue(dismissed.ErrorMessage);

        IReadOnlyList<SecureNowQuestionRecord> afterFirst =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> afterSecond =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        const int expectedAfterDismissCount = expectedOpenQuestionCount - 1;
        afterFirst.Should().HaveCount(expectedAfterDismissCount);
        afterSecond.Should().HaveCount(expectedOpenQuestionCount);
        afterFirst.Should().NotContain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
        afterSecond.Should().ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);
    }

    [SkippableFact]
    public async Task Sql_multi_subscription_pack_dismiss_on_one_subscription_leaves_other_subscription_open()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string firstSubscriptionId = Guid.NewGuid().ToString("D");
        string secondSubscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<(Guid SnapshotId, string SubscriptionId)> MaterializeSubscriptionSnapshotAsync(
            string subscriptionId,
            string siteName)
        {
            string armId =
                $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/{siteName}";
            byte[] zip = BuildZip(subscriptionId, armId, resourceType);
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = $"{siteName}.zip",
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return (snapshotId, subscriptionId);
        }

        (Guid firstSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            firstSubscriptionId,
            "app-lab-alpha");
        (Guid secondSnapshotId, string _) = await MaterializeSubscriptionSnapshotAsync(
            secondSubscriptionId,
            "app-lab-beta");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> secondBefore =
            await service.ListQuestionsAsync(scope, secondSnapshotId);
        SecureNowQuestionRecord secondPack = secondBefore
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        secondPack.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        secondPack.SubscriptionId.Should().Be(secondSubscriptionId);

        IReadOnlyList<SecureNowQuestionRecord> firstBefore =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        SecureNowQuestionRecord firstPack = firstBefore
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;

        SecureNowQuestionDispositionMutationResult dismissed = await service.IgnoreAsync(
            scope,
            firstSnapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = firstSubscriptionId,
                ResourceId = string.Empty,
                QuestionKey = firstPack.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = null,
                AnswerText = null,
                Reason = SubscriptionOwnershipDismissReason,
                EvidenceFingerprint = firstPack.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        dismissed.Succeeded.Should().BeTrue(dismissed.ErrorMessage);

        SecureNowQuestionDispositionRecord? firstRow = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            firstSubscriptionId,
            firstSubscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        firstRow.Should().NotBeNull();
        firstRow!.Status.Should().Be(SecureNowQuestionDispositionStatus.Ignored);

        SecureNowQuestionDispositionRecord? foreignSubscriptionRow = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            secondSubscriptionId,
            secondSubscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        foreignSubscriptionRow.Should().BeNull("pack dismiss rows must not leak across subscription ids");

        IReadOnlyList<SecureNowQuestionRecord> secondAfter =
            await service.ListQuestionsAsync(scope, secondSnapshotId);
        SecureNowQuestionRecord secondPackAfter = secondAfter
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        secondPackAfter.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);

        ScopeContext foreignTenant = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };
        ScopeContext foreignProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };

        (await dispositions.TryGetByIdentityAsync(
                foreignTenant.TenantId,
                firstSubscriptionId,
                firstSubscriptionId,
                SubscriptionOwnershipQuestionKey,
                CancellationToken.None))
            .Should()
            .BeNull("dismissed pack disposition rows must not cross tenant boundaries");

        (await service.ListQuestionsAsync(foreignTenant, firstSnapshotId))
            .Should()
            .BeEmpty("a foreign tenant cannot compile the dismissed subscription queue");
        (await service.ListQuestionsAsync(foreignTenant, secondSnapshotId))
            .Should()
            .BeEmpty("a foreign tenant cannot compile the sibling subscription queue");

        (await service.ListQuestionsAsync(foreignProject, secondSnapshotId))
            .Should()
            .BeEmpty("a foreign project cannot compile the open second-subscription queue");
    }

    [SkippableFact]
    public async Task Sql_identical_package_bytes_replayed_on_two_snapshots_match_question_queues()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab-replay";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        async Task<Guid> MaterializeSnapshotFromSharedZipAsync(string originalFileName)
        {
            Guid packageId = Guid.NewGuid();
            Guid snapshotId = Guid.NewGuid();

            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = packageId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CreatedUtc = createdUtc,
                SchemaVersion = 2,
                ScriptVersion = "securenow-offline-test",
                CollectionTimestampUtc = createdUtc,
                SubscriptionId = subscriptionId,
                OriginalFileName = originalFileName,
                ManifestJson = "{}",
                PackageBytes = zip,
            }, CancellationToken.None);

            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = packageId,
                SubscriptionId = subscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            }, CancellationToken.None);

            AzureInventorySnapshotMaterializeResult materializeResult =
                await materializer.TryMaterializePackageAsync(
                    scope,
                    snapshotId,
                    packageId,
                    zip,
                    AzureInventoryCaptureMethod.CustomerScript,
                    "securenow-offline-test");

            materializeResult.Succeeded.Should().BeTrue(materializeResult.ErrorMessage);

            return snapshotId;
        }

        Guid firstSnapshotId = await MaterializeSnapshotFromSharedZipAsync("replay-pass-one.zip");
        Guid secondSnapshotId = await MaterializeSnapshotFromSharedZipAsync("replay-pass-two.zip");

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            Mock.Of<IAuditService>(),
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> firstQueue =
            await service.ListQuestionsAsync(scope, firstSnapshotId);
        IReadOnlyList<SecureNowQuestionRecord> secondQueue =
            await service.ListQuestionsAsync(scope, secondSnapshotId);

        firstQueue.Should().NotBeEmpty();
        secondQueue.Should().HaveCount(firstQueue.Count);

        static IEnumerable<(string QuestionKey, string? ResourceId, string EvidenceFingerprint)> ProjectQuestionQueue(
            IReadOnlyList<SecureNowQuestionRecord> questions) =>
            questions
                .OrderBy(question => question.QuestionKey, StringComparer.Ordinal)
                .ThenBy(question => question.ResourceId ?? string.Empty, StringComparer.Ordinal)
                .Select(question => (question.QuestionKey, (string?)question.ResourceId, question.EvidenceFingerprint));

        IEnumerable<(string QuestionKey, string? ResourceId, string EvidenceFingerprint)> firstProjection =
            ProjectQuestionQueue(firstQueue);
        IEnumerable<(string QuestionKey, string? ResourceId, string EvidenceFingerprint)> secondProjection =
            ProjectQuestionQueue(secondQueue);

        secondProjection.Should().Equal(firstProjection);
    }

    [SkippableFact]
    public async Task Sql_policy_pack_elicitation_and_code_only_disposition_survive_sql_readback_and_reload()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CreatedUtc = createdUtc,
            SchemaVersion = 2,
            ScriptVersion = "securenow-offline-test",
            CollectionTimestampUtc = createdUtc,
            SubscriptionId = subscriptionId,
            OriginalFileName = "offline-test.zip",
            ManifestJson = "{}",
            PackageBytes = zip,
        }, CancellationToken.None);

        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = packageId,
            SubscriptionId = subscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Pending,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        }, CancellationToken.None);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        AzureInventorySnapshotMaterializeResult result =
            await materializer.TryMaterializePackageAsync(
                scope, snapshotId, packageId, zip,
                AzureInventoryCaptureMethod.CustomerScript,
                "securenow-offline-test");

        result.Succeeded.Should().BeTrue(result.ErrorMessage);

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> openQuestions =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord packQuestion = openQuestions
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        packQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        packQuestion.Source.Should().Be(SecureNowQuestionSource.PolicyPack);
        packQuestion.ScopeKind.Should().Be(SecureNowQuestionScopeKind.Subscription);
        packQuestion.ResourceId.Should().BeEmpty();
        packQuestion.AnswerText.Should().BeNull();
        packQuestion.AnswerCodes.Should().Contain(SubscriptionOwnershipAnswerCode);

        SecureNowQuestionDispositionMutationResult answered = await service.AnswerAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = subscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = $"  {SubscriptionOwnershipAnswerCode}  ",
                AnswerText = null,
                Reason = SubscriptionOwnershipReason,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        answered.Succeeded.Should().BeTrue(answered.ErrorMessage);
        answered.Record.Should().NotBeNull();
        answered.Record!.AnswerCode.Should().Be(SubscriptionOwnershipAnswerCode);
        answered.Record.AnswerText.Should().BeNull();
        answered.Record.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);
        answered.Record.AuditEntries.Should().ContainSingle(entry => entry.Action == "Answered");

        SecureNowQuestionDispositionRecord? row = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            subscriptionId,
            subscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        row.Should().NotBeNull();
        row!.DispositionId.Should().Be(answered.Record.DispositionId);
        row.Status.Should().Be(SecureNowQuestionDispositionStatus.Answered);
        row.AnswerCode.Should().Be(SubscriptionOwnershipAnswerCode);
        row.AnswerText.Should().BeNull();
        row.Reason.Should().Be(SubscriptionOwnershipReason);
        row.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);

        IReadOnlyList<SecureNowQuestionRecord> reloaded =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord answeredQuestion = reloaded
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        answeredQuestion.DispositionId.Should().Be(answered.Record.DispositionId);
        answeredQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Answered);
        answeredQuestion.AnswerCode.Should().Be(SubscriptionOwnershipAnswerCode);
        answeredQuestion.AnswerText.Should().BeNull();
        answeredQuestion.Reason.Should().Be(SubscriptionOwnershipReason);
        answeredQuestion.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);
    }

    [SkippableFact]
    public async Task Sql_answered_pack_disposition_expiry_transition_relists_open_question()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        DateTime createdUtc = DateTime.UtcNow;
        DateTime futureExpirationUtc = DateTime.UtcNow.AddDays(14);

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CreatedUtc = createdUtc,
            SchemaVersion = 2,
            ScriptVersion = "securenow-offline-test",
            CollectionTimestampUtc = createdUtc,
            SubscriptionId = subscriptionId,
            OriginalFileName = "offline-test.zip",
            ManifestJson = "{}",
            PackageBytes = zip,
        }, CancellationToken.None);

        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = packageId,
            SubscriptionId = subscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Pending,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        }, CancellationToken.None);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        AzureInventorySnapshotMaterializeResult result =
            await materializer.TryMaterializePackageAsync(
                scope, snapshotId, packageId, zip,
                AzureInventoryCaptureMethod.CustomerScript,
                "securenow-offline-test");

        result.Succeeded.Should().BeTrue(result.ErrorMessage);

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> openQuestions =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord packQuestion = openQuestions
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        packQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);

        SecureNowQuestionDispositionMutationResult answered = await service.AnswerAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = subscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = SubscriptionOwnershipAnswerCode,
                AnswerText = null,
                Reason = SubscriptionOwnershipReason,
                ExpirationUtc = futureExpirationUtc,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        answered.Succeeded.Should().BeTrue(answered.ErrorMessage);
        answered.Record!.ExpirationUtc.Should().BeCloseTo(futureExpirationUtc, TimeSpan.FromSeconds(2));

        IReadOnlyList<SecureNowQuestionRecord> beforeExpiryTransition =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord answeredQuestion = beforeExpiryTransition
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        answeredQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Answered);
        answeredQuestion.DispositionId.Should().Be(answered.Record.DispositionId);

        DateTime expiredUtc = DateTime.UtcNow.AddMinutes(-10);
        using IDbConnection connection = await factory.CreateOpenConnectionAsync(CancellationToken.None);
        int rowsUpdated = await connection.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE dbo.SecureNowQuestionDispositions
                SET ExpirationUtc = @ExpirationUtc
                WHERE DispositionId = @DispositionId
                """,
                new
                {
                    ExpirationUtc = expiredUtc,
                    DispositionId = answered.Record.DispositionId,
                },
                cancellationToken: CancellationToken.None));
        rowsUpdated.Should().Be(1);

        SecureNowQuestionDispositionRecord? sqlRow = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            subscriptionId,
            subscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        sqlRow.Should().NotBeNull();
        sqlRow!.Status.Should().Be(SecureNowQuestionDispositionStatus.Answered);
        sqlRow.ExpirationUtc.Should().BeBefore(DateTime.UtcNow);
        sqlRow.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);

        IReadOnlyList<SecureNowQuestionRecord> afterExpiryTransition =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord relistedOpen = afterExpiryTransition
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        relistedOpen.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        relistedOpen.DispositionId.Should().BeNull();
        relistedOpen.AnswerCode.Should().BeNull();
        relistedOpen.AnswerText.Should().BeNull();
        relistedOpen.Reason.Should().BeNull();
        relistedOpen.ExpirationUtc.Should().BeNull();
        relistedOpen.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);
    }

    [SkippableFact]
    public async Task Sql_inferred_connection_confirm_clears_compiler_question_and_preserves_pack_elicitation()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        Guid connectionId = Guid.NewGuid();
        DateTime createdUtc = DateTime.UtcNow;
        const string inferredRuleName = "unresolved-host";
        string inferredQuestionKey = $"{inferredRuleName}-{connectionId:N}@v1";

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);
        SqlOperatorInferredConnectionRepository inferredConnections = new(factory);

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CreatedUtc = createdUtc,
            SchemaVersion = 2,
            ScriptVersion = "securenow-offline-test",
            CollectionTimestampUtc = createdUtc,
            SubscriptionId = subscriptionId,
            OriginalFileName = "offline-test.zip",
            ManifestJson = "{}",
            PackageBytes = zip,
        }, CancellationToken.None);

        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = packageId,
            SubscriptionId = subscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Pending,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        }, CancellationToken.None);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        AzureInventorySnapshotMaterializeResult materialized =
            await materializer.TryMaterializePackageAsync(
                scope, snapshotId, packageId, zip,
                AzureInventoryCaptureMethod.CustomerScript,
                "securenow-offline-test");

        materialized.Succeeded.Should().BeTrue(materialized.ErrorMessage);
        string armIdLower = armId.ToLowerInvariant();

        await inferredConnections.UpsertProposalsAsync(
        [
            new OperatorInferredConnectionRecord
            {
                ConnectionId = connectionId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = snapshotId,
                Status = OperatorInferredConnectionStatus.Proposed,
                Source = OperatorInferredConnectionSource.Questionnaire,
                RuleName = inferredRuleName,
                QuestionText = "Does the fixture factory connect to the inferred host?",
                FromArmId = armIdLower,
                ToHost = "inferred.example.com",
                ProposalPayloadHashSha256 = [0xab],
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc,
            },
        ],
            CancellationToken.None);

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService questionService = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: inferredConnections,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> beforeConfirm =
            await questionService.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord inferredQuestion = beforeConfirm
            .Should()
            .ContainSingle(question => question.QuestionKey == inferredQuestionKey)
            .Subject;
        inferredQuestion.Source.Should().Be(SecureNowQuestionSource.InferredConnection);
        inferredQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);

        SecureNowQuestionRecord packBeforeConfirm = beforeConfirm
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        packBeforeConfirm.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);

        Mock<IArchLucidUnitOfWork> inferredUnitOfWork = new();
        inferredUnitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        inferredUnitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        inferredUnitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        inferredUnitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        Mock<IArchLucidUnitOfWorkFactory> inferredUnitOfWorkFactory = new();
        inferredUnitOfWorkFactory
            .Setup(f => f.CreateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(inferredUnitOfWork.Object);

        OperatorInferredConnectionService inferredService = new(
            inferredConnections,
            snapshots,
            Mock.Of<IInferenceQuestionnaireItemGenerator>(),
            audit.Object,
            inferredUnitOfWorkFactory.Object,
            NullLogger<OperatorInferredConnectionService>.Instance);

        OperatorInferredConnectionMutationResult confirmed = await inferredService.ConfirmAsync(
            scope,
            snapshotId,
            new OperatorInferredConnectionConfirmRequest { ConnectionId = connectionId },
            "securenow-offline-lab",
            CancellationToken.None);

        confirmed.Succeeded.Should().BeTrue();

        OperatorInferredConnectionRecord? storedInferred =
            await inferredConnections.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), connectionId, CancellationToken.None);
        storedInferred.Should().NotBeNull();
        storedInferred!.Status.Should().Be(OperatorInferredConnectionStatus.Confirmed);

        IReadOnlyList<SecureNowQuestionRecord> afterConfirm =
            await questionService.ListQuestionsAsync(scope, snapshotId);
        afterConfirm.Should().NotContain(question => question.QuestionKey == inferredQuestionKey);

        SecureNowQuestionRecord packAfterConfirm = afterConfirm
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        packAfterConfirm.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        packAfterConfirm.EvidenceFingerprint.Should().Be(packBeforeConfirm.EvidenceFingerprint);

        ScopeContext foreignProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };
        (await inferredConnections.TryGetByIdInScopeAsync(
                foreignProject.ToProjectScopeKey(),
                connectionId,
                CancellationToken.None))
            .Should()
            .BeNull("inferred connection rows must not cross project scope");
    }

    [SkippableFact]
    public async Task Sql_pack_question_dismiss_suppresses_elicitation_and_readback_isolates_scope()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string subscriptionId = Guid.NewGuid().ToString("D");
        const string resourceType = "Microsoft.Web/sites";
        string armId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg-lab/providers/Microsoft.Web/sites/app-lab";
        byte[] zip = BuildZip(subscriptionId, armId, resourceType);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        DateTime createdUtc = DateTime.UtcNow;

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlCloudResourceIdentityDirectory identityDirectory = new(factory);
        SqlSecureNowQuestionDispositionRepository dispositions = new(factory);

        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CreatedUtc = createdUtc,
            SchemaVersion = 2,
            ScriptVersion = "securenow-offline-test",
            CollectionTimestampUtc = createdUtc,
            SubscriptionId = subscriptionId,
            OriginalFileName = "offline-test.zip",
            ManifestJson = "{}",
            PackageBytes = zip,
        }, CancellationToken.None);

        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            PackageId = packageId,
            SubscriptionId = subscriptionId,
            CaptureStatus = AzureInventoryCaptureStatus.Pending,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc,
        }, CancellationToken.None);

        Mock<IAzureInventorySnapshotPostMaterializeCoordinator> noPathRunner = new();
        noPathRunner.Setup(x => x.OnSnapshotMaterializedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotMaterializer materializer = new(
            snapshots,
            identityDirectory,
            noPathRunner.Object,
            NullLogger<AzureInventorySnapshotMaterializer>.Instance);

        AzureInventorySnapshotMaterializeResult result =
            await materializer.TryMaterializePackageAsync(
                scope, snapshotId, packageId, zip,
                AzureInventoryCaptureMethod.CustomerScript,
                "securenow-offline-test");

        result.Succeeded.Should().BeTrue(result.ErrorMessage);

        EffectiveGovernanceLoader governanceLoader =
            await SeedSubscriptionOwnershipPolicyPackAsync(factory, scope, CancellationToken.None);
        AzureInventorySnapshotGraphResolver graphResolver = new(snapshots);
        Mock<IAuditService> audit = new();
        audit
            .Setup(item => item.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        SecureNowQuestionDispositionService service = CreateDispositionService(
            dispositions,
            snapshots,
            audit.Object,
            inferredConnectionRepository: null,
            effectiveGovernanceLoader: governanceLoader,
            graphResolver: graphResolver);

        IReadOnlyList<SecureNowQuestionRecord> openQuestions =
            await service.ListQuestionsAsync(scope, snapshotId);
        SecureNowQuestionRecord packQuestion = openQuestions
            .Should()
            .ContainSingle(question => question.QuestionKey == SubscriptionOwnershipQuestionKey)
            .Subject;
        packQuestion.Status.Should().Be(SecureNowQuestionDispositionStatus.Open);
        packQuestion.Source.Should().Be(SecureNowQuestionSource.PolicyPack);

        SecureNowQuestionDispositionMutationResult dismissed = await service.IgnoreAsync(
            scope,
            snapshotId,
            new SecureNowQuestionDispositionWriteRequest
            {
                SubscriptionId = subscriptionId,
                ResourceId = string.Empty,
                QuestionKey = packQuestion.QuestionKey,
                Source = SecureNowQuestionSource.PolicyPack,
                ScopeKind = SecureNowQuestionScopeKind.Subscription,
                AnswerCode = null,
                AnswerText = null,
                Reason = SubscriptionOwnershipDismissReason,
                EvidenceFingerprint = packQuestion.EvidenceFingerprint,
            },
            "securenow-offline-lab");

        dismissed.Succeeded.Should().BeTrue(dismissed.ErrorMessage);
        dismissed.Record.Should().NotBeNull();
        dismissed.Record!.Status.Should().Be(SecureNowQuestionDispositionStatus.Ignored);
        dismissed.Record.Reason.Should().Be(SubscriptionOwnershipDismissReason);
        dismissed.Record.AuditEntries.Should().ContainSingle(entry => entry.Action == "Ignored");

        SecureNowQuestionDispositionRecord? row = await dispositions.TryGetByIdentityAsync(
            scope.TenantId,
            subscriptionId,
            subscriptionId,
            SubscriptionOwnershipQuestionKey,
            CancellationToken.None);
        row.Should().NotBeNull();
        row!.DispositionId.Should().Be(dismissed.Record.DispositionId);
        row.Status.Should().Be(SecureNowQuestionDispositionStatus.Ignored);
        row.Reason.Should().Be(SubscriptionOwnershipDismissReason);
        row.EvidenceFingerprint.Should().Be(packQuestion.EvidenceFingerprint);

        IReadOnlyList<SecureNowQuestionRecord> reloaded =
            await service.ListQuestionsAsync(scope, snapshotId);
        reloaded.Should().NotContain(question => question.QuestionKey == SubscriptionOwnershipQuestionKey);

        ScopeContext foreignTenant = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };
        ScopeContext foreignProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };

        (await dispositions.TryGetByIdentityAsync(
                foreignTenant.TenantId,
                subscriptionId,
                subscriptionId,
                SubscriptionOwnershipQuestionKey,
                CancellationToken.None))
            .Should()
            .BeNull("dismiss disposition rows must not cross tenant boundaries");
        (await service.ListQuestionsAsync(foreignProject, snapshotId))
            .Should()
            .BeEmpty("a foreign project cannot reload the dismissed pack question queue");
    }

    private static async Task<EffectiveGovernanceLoader> SeedSubscriptionOwnershipPolicyPackAsync(
        SqlConnectionFactory factory,
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        FixedScopeContextProvider scopeProvider = new(scope);
        SqlPrimaryMirroredReadReplicaConnectionFactory readMirror = new(factory);
        DapperPolicyPackRepository packRepository = new(factory, readMirror, scopeProvider);
        DapperPolicyPackVersionRepository versionRepository = new(factory, readMirror, scopeProvider);
        DapperPolicyPackAssignmentRepository assignmentRepository = new(
            factory,
            readMirror,
            NullLogger<DapperPolicyPackAssignmentRepository>.Instance);

        Guid packId = Guid.NewGuid();
        const string packVersion = "1.0.0";
        DateTime now = DateTime.UtcNow;
        const string contentJson =
            """
            {
              "complianceRuleIds": [],
              "complianceRuleKeys": [],
              "alertRuleIds": [],
              "compositeAlertRuleIds": [],
              "advisoryDefaults": {},
              "elicitationQuestions": [
                {
                  "questionKey": "subscription-ownership",
                  "prompt": "Does this subscription workload have an owner?",
                  "tier": "Must",
                  "answerKind": "Bool"
                }
              ]
            }
            """;

        await packRepository.CreateAsync(
            new PolicyPack
            {
                PolicyPackId = packId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                Name = "SecureNow offline replay pack",
                Description = "Evidence Lab SQL question replay fixture",
                PackType = PolicyPackType.TenantCustom,
                Status = PolicyPackStatus.Active,
                CreatedUtc = now,
                CurrentVersion = packVersion,
            },
            cancellationToken);

        await versionRepository.CreateAsync(
            new PolicyPackVersion
            {
                PolicyPackVersionId = Guid.NewGuid(),
                PolicyPackId = packId,
                Version = packVersion,
                ContentJson = contentJson,
                CreatedUtc = now,
                IsPublished = true,
            },
            cancellationToken);

        await assignmentRepository.CreateAsync(
            new PolicyPackAssignment
            {
                AssignmentId = Guid.NewGuid(),
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PolicyPackId = packId,
                PolicyPackVersion = packVersion,
                ScopeLevel = GovernanceScopeLevel.Project,
                IsEnabled = true,
                AssignedUtc = now,
            },
            cancellationToken);

        EffectiveGovernanceResolver resolver = new(
            assignmentRepository,
            packRepository,
            versionRepository,
            NullPlatformBundledPolicyPackAvailability.Instance);

        return new EffectiveGovernanceLoader(resolver);
    }

    private sealed class FixedScopeContextProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;

        public ScopeResolution ResolveCurrentScope() =>
            ScopeResolution.FromUniformSource(scope, ScopeSource.Default);
    }

    private static byte[] BuildZip(string subscriptionId, string armId, string type)
    {
        using MemoryStream bytes = new();
        using (ZipArchive archive = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(archive, "manifest.json",
                $$"""
                  {
                    "schemaVersion": 2,
                    "scriptVersion": "securenow-offline-test",
                    "collectionTimestamp": "2026-11-01T00:00:00Z",
                    "subscriptionId": "{{subscriptionId}}",
                    "scope": "/subscriptions/{{subscriptionId}}",
                    "switchesUsed": [],
                    "azModuleVersion": "test"
                  }
                  """);
            Write(archive, "resources.json",
                $$"""
                  [{
                    "resourceId": "{{armId}}",
                    "resourceType": "{{type}}",
                    "name": "app-lab",
                    "location": "eastus",
                    "resourceGroup": "rg-lab",
                    "properties": {}
                  }]
                  """);
        }

        return bytes.ToArray();
    }

    private static void Write(ZipArchive archive, string entry, string text)
    {
        using StreamWriter writer = new(archive.CreateEntry(entry).Open(), new UTF8Encoding(false));
        writer.Write(text);
    }

    private static SecureNowQuestionDispositionService CreateDispositionService(
        ISecureNowQuestionDispositionRepository dispositions,
        IAzureInventorySnapshotRepository snapshots,
        IAuditService audit,
        IOperatorInferredConnectionRepository? inferredConnectionRepository = null,
        ArchLucid.Core.Persistence.Ports.IEffectiveGovernanceLoader? effectiveGovernanceLoader = null,
        IAzureInventorySnapshotGraphResolver? graphResolver = null)
    {
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        return new SecureNowQuestionDispositionService(
            dispositions,
            snapshots,
            audit,
            factory.Object,
            NullLogger<SecureNowQuestionDispositionService>.Instance,
            inferredConnectionRepository,
            effectiveGovernanceLoader,
            graphResolver);
    }

}
