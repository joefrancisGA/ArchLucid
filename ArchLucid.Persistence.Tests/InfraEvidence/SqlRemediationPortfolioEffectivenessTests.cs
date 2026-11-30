using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;

using Xunit.Abstractions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
public sealed class SqlRemediationPortfolioEffectivenessTests(
    SqlServerDisposablePersistenceFixture fixture, ITestOutputHelper output)
{
    private const string PatternVersion = "1.0.0";
    private static readonly DateTime Before = new(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Applied = Before.AddMinutes(5);
    private static readonly DateTime After = Before.AddHours(1);

    [SkippableFact]
    public async Task Portfolio_credits_only_the_fresh_matching_SQL_verification_receipt()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ProjectScopeKey otherProject = ProjectScopeKey.Create(project.TenantId, project.WorkspaceId, Guid.NewGuid());
        ScopeContext scope = Context(project);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlAzureExtractorPackageRepository packages = new(factory);
        SqlRemediationInstanceRepository instances = new(factory);
        SqlRemediationPatternRepository patterns = new(factory);
        SqlRemediationPatternMatchRepository matches = new(factory);
        ProjectScopedOperationalSecurityFindingRepositoryAdapter findings = new(new SqlOperationalSecurityFindingRepository(factory));
        Guid target = Guid.NewGuid();
        Guid findingId = Guid.NewGuid();
        Guid pattern = Guid.NewGuid();
        Guid revision = Guid.NewGuid();
        string patternKey = "fnd093." + pattern.ToString("N");
        await SeedPrerequisitesAsync(project, findingId, target, pattern, revision, patternKey);

        var baseline = await CaptureAsync(scope, Before, complete: true, enabled: false);
        var fresh = await CaptureAsync(scope, After, complete: true, enabled: true);
        var stale = await CaptureAsync(scope, Applied, complete: true, enabled: true);
        var partial = await CaptureAsync(scope, After, complete: false, enabled: true);
        var foreign = await CaptureAsync(Context(otherProject), After, complete: true, enabled: true);
        var different = await CaptureAsync(scope, After.AddMinutes(1), complete: true, enabled: true);

        await matches.InsertMatchResultInScopeAsync(project, new()
        {
            MatchResultId = Guid.NewGuid(), TenantId = project.TenantId, FindingId = findingId,
            PatternId = pattern, VersionId = revision, PatternKey = patternKey, PatternVersion = PatternVersion,
            MatchKind = RemediationPatternMatchKind.ExactMatch, MatchSource = RemediationPatternMatchSource.Deterministic,
            ExplainText = "Synthetic scoped fixture match.", IsActive = true, MatchedUtc = Before,
        });
        var finding = Assert.Single(await findings.ListByIdsInScopeAsync(project, [findingId]));
        var approved = await patterns.TryGetCurrentApprovedVersionAsync(project.TenantId, pattern);
        var match = await matches.TryGetActiveMatchInScopeAsync(project, findingId);
        Assert.NotNull(approved);
        Assert.NotNull(match);
        var evidenceRef = RemediationPortfolioGraphBuilder.Reference(finding);
        var binding = new PortfolioBinding(ProjectSnapshotScopeKey.Create(project, baseline.Id),
            baseline.Hash, "fixture-policy", "fixture-engine", "fixture-risk");
        var action = new PortfolioActionProposal(Guid.NewGuid(), "reviewed-control", target, pattern, revision, [findingId],
            [evidenceRef, RemediationPortfolioGraphBuilder.Reference(approved.Version), RemediationPortfolioGraphBuilder.Reference(match)]);
        var cause = new PortfolioCauseProposal(Guid.NewGuid(), [findingId], PortfolioSupport.Reviewed, [evidenceRef]);
        var scenario = new PortfolioScenarioProposal(Guid.NewGuid(), cause.Key, [findingId], PortfolioSupport.Reviewed, [evidenceRef]);
        RemediationPortfolioProposal proposal = new(binding, true, [action], [cause], [scenario], [],
            [new(scenario.Key, [action.Key], PortfolioSupport.Reviewed, [evidenceRef])]);
        RemediationPortfolioGraphReader graphReader = new(snapshots, findings, Strict<ISecurityEvidencePathRepository>(),
            Strict<ISecurityEvidenceCutPointRepository>(), matches, patterns);
        var graph = await graphReader.ReadAsync(binding.Scope, proposal, RemediationPortfolioGraphBuilder.ComputeProposalSha256(proposal));
        string actionId = Assert.Single(graph.Actions).Id;
        string scenarioId = Assert.Single(graph.Scenarios).Id;
        Assert.True(graph.EvaluateSelection([actionId]).Feasible);
        PortfolioOptimizationPin pin = new(binding, graph.GraphSha256);
        string observationHash = Digest("independent synthetic evidence: enforced reviewed control removes only this exposure");
        PortfolioImpactCapture capture = new(pin, "fixture-observations", true,
            [new("control", PortfolioControlState.NotEnforced)],
            [new(scenarioId, true, [new("declared", Digest("baseline fixture observation"),
                [new("control", PortfolioControlState.NotEnforced)])])]);
        PortfolioImpactPlan plan = new(pin, null, [actionId], [new(actionId, Digest("worked control change"),
            [new("control", PortfolioControlState.NotEnforced, PortfolioControlState.Enforced)])]);
        string planHash = RemediationPortfolioImpactEvaluator.PlanSha256(plan);
        PortfolioImpactPin impactPin = new(pin, RemediationPortfolioImpactEvaluator.CaptureSha256(capture), planHash);
        var modeled = new RemediationPortfolioImpactEvaluator(TimeProvider.System).Evaluate(
            impactPin, graph, capture, plan, new(10_000, TimeSpan.FromSeconds(5)));
        Assert.True(modeled.FullComparisonPassed);
        Assert.Equal(PortfolioExposureState.AbsentWithinCoverage, Assert.Single(modeled.Scenarios).Proposed);

        // The test begins with a fixed synthetic attestation. The real verification service, rather than the
        // seed, must create the result, the status transition, and the append-only verification event.
        RemediationInstanceService service = new(
            new ProjectScopedRemediationInstanceRepositoryAdapter(instances), matches, patterns,
            Strict<IOperationalSecurityExceptionRepository>(), snapshots, Strict<IAdvisoryTerraformRepresentationService>(),
            Strict<IAuditService>(), findings,
            Strict<IRemediationPathNarrativeBuilder>(), Strict<ISecurityEvidencePathRepository>(),
            Strict<IAuditManualEvidenceRepository>(), Strict<IAuthorityQueryService>(), Strict<IManifestHashService>(),
            Strict<IVerifiedRemediationControlAssociationRepository>());
        // Use fresh repository handles for consumer readback, not the original service instance.
        SqlConnectionFactory readFactory = new(fixture.ConnectionString);
        SqlRemediationInstanceRepository persistedRows = new(readFactory);
        PortfolioEffectivenessReader reader = new(persistedRows, new SqlAzureInventorySnapshotRepository(readFactory));

        Guid freshInstance = await SeedImplementedAsync();
        AssertUnknown(await ReadAsync(freshInstance, fresh));
        var verification = await service.VerifyAsync(scope, freshInstance, fresh.Id, "fixture-verifier");
        Assert.True(verification.Succeeded, verification.ErrorMessage ?? string.Join("; ", verification.Blockers));
        var verified = await RequireInstanceAsync(freshInstance);
        Assert.Equal(RemediationInstanceStatus.Verified, verified.Status);
        Assert.Equal(fresh.Id, verified.VerificationSnapshotId);
        Assert.NotNull(verified.VerificationResultJson);
        var evidence = Assert.Single(await persistedRows.ListEvidenceByInstanceInScopeAsync(project, freshInstance));
        Assert.Equal(RemediationEvidencePhase.Verify, evidence.Phase);
        Assert.Equal("fixture-verifier", evidence.ActorKey);
        Assert.Equal(verified.VerificationResultJson, evidence.PayloadJson);

        var measured = await ReadAsync(freshInstance, fresh);
        Assert.Equal(PortfolioEffectivenessStatus.Measured, measured.Status);
        Assert.Equal(PortfolioObservedComparison.Agrees, Assert.Single(measured.Scenarios).Comparison);
        Assert.Equal(observationHash, Assert.Single(measured.Scenarios).ObservedEvidenceSha256);
        Assert.Equal(freshInstance, Assert.Single(measured.VerifiedActionReceipts).InstanceId);
        AssertUnknown(await ReadAsync(freshInstance, different));
        var unfiltered = await snapshots.ListResourcesBySnapshotIdPagedAsync(scope, fresh.Id, page: 1, pageSize: 1);
        Assert.True(unfiltered.HasValue);
        Assert.Equal(1, unfiltered.Value.TotalCount);
        Assert.Equal(target, Assert.Single(unfiltered.Value.Items).CloudResourceId);
        var noMatch = await snapshots.ListResourcesBySnapshotIdPagedAsync(scope, fresh.Id, 1, 1, Guid.NewGuid());
        Assert.True(noMatch.HasValue);
        Assert.Equal(0, noMatch.Value.TotalCount);
        Assert.Empty(noMatch.Value.Items);
        Assert.Equal(verified.RowVersion, (await RequireInstanceAsync(freshInstance)).RowVersion);
        Assert.Equal(evidence.EvidenceId,
            Assert.Single(await persistedRows.ListEvidenceByInstanceInScopeAsync(project, freshInstance)).EvidenceId);
        output.WriteLine("Fresh verification and evidence event round-tripped. A different complete snapshot earned no credit.");

        foreach (var invalid in new[] { stale, partial })
        {
            Guid id = await SeedImplementedAsync();
            Assert.False((await service.VerifyAsync(scope, id, invalid.Id, "fixture-verifier")).Succeeded);
            var persisted = await RequireInstanceAsync(id);
            Assert.Equal(RemediationInstanceStatus.VerificationFailed, persisted.Status);
            Assert.Equal(persisted.VerificationResultJson,
                Assert.Single(await persistedRows.ListEvidenceByInstanceInScopeAsync(project, id)).PayloadJson);
            AssertUnknown(await ReadAsync(id, invalid));
        }

        Guid foreignInstance = await SeedImplementedAsync();
        Assert.False((await service.VerifyAsync(scope, foreignInstance, foreign.Id, "fixture-verifier")).Succeeded);
        Assert.Null(await snapshots.TryGetBySnapshotIdAsync(scope, foreign.Id));
        Assert.Equal(RemediationInstanceStatus.ChangeImplemented, (await RequireInstanceAsync(foreignInstance)).Status);
        Assert.Empty(await persistedRows.ListEvidenceByInstanceInScopeAsync(project, foreignInstance));
        AssertUnknown(await ReadAsync(foreignInstance, foreign));
        Assert.Null(await persistedRows.TryGetByIdInScopeAsync(otherProject, freshInstance));
        output.WriteLine("Equal-to-attestation, partial, and foreign-project captures did not earn credit.");

        async Task<(Guid Id, string Hash)> CaptureAsync(ScopeContext owner, DateTime captured, bool complete, bool enabled)
        {
            Guid package = Guid.NewGuid();
            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = package, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId,
                CreatedUtc = captured, SchemaVersion = 1, OriginalFileName = "synthetic-fnd093.zip",
                ManifestJson = "{}", PackageBytes = [0x50, 0x4B],
            });
            Guid id = Guid.NewGuid();
            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId,
                PackageId = package, CapturedUtc = captured, CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = captured, UpdatedUtc = captured,
            });
            Guid resourceRow = Guid.NewGuid();
            string digest = Digest($"synthetic-capture/{id:N}/{enabled}/{complete}");
            await snapshots.MaterializeSnapshotAsync(owner, id, new()
            {
                CaptureStatus = complete ? AzureInventoryCaptureStatus.Succeeded : AzureInventoryCaptureStatus.Partial,
                CaptureMethod = AzureInventoryCaptureMethod.CustomerScript,
                CompletenessScore = complete ? 1m : 0.5m, ResourceCount = 1,
                ContentHashSha256 = Convert.FromHexString(digest), CollectorVersion = "fnd093-synthetic/1",
                Resources = [new()
                {
                    ResourceRowId = resourceRow, SnapshotId = id, TenantId = owner.TenantId, CloudResourceId = target,
                    AzureResourceId = "/subscriptions/test/resourceGroups/test/providers/Microsoft.Storage/storageAccounts/test",
                    ResourceType = "Microsoft.Storage/storageAccounts",
                }],
                Properties = [new()
                {
                    ResourceRowId = resourceRow, PropertyKey = "reviewedControl",
                    PropertyValue = enabled ? "true" : "false",
                }],
            });
            return (id, digest);
        }

        async Task<Guid> SeedImplementedAsync()
        {
            Guid id = Guid.NewGuid();
            // The runtime create procedure admits only Classified. This disposable-catalog seed
            // supplies earlier lifecycle state and deliberately does not insert a verification receipt.
            await using SqlConnection connection = new(fixture.ConnectionString);
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                """
                INSERT INTO dbo.RemediationInstances
                    (InstanceId, TenantId, WorkspaceId, ProjectId, FindingId, PatternId, PatternVersionId,
                     PatternKey, FrozenPatternVersion, AutomationLevel, Status, CloudResourceId, ExecutionSnapshotId,
                     CreatedByActorKey, ApprovedByActorKey, ApprovedUtc, ExecutedUtc, ChangeImplementedUtc, CreatedUtc, UpdatedUtc)
                VALUES (@id, @TenantId, @WorkspaceId, @ProjectId, @findingId, @pattern, @revision,
                        @patternKey, @PatternVersion, @Automation, @Status, @target, @BaselineId,
                        N'fixture-author', N'fixture-approver', @ApprovedUtc, @ExecutedUtc, @Applied, @Before, @Applied);
                """,
                new
                {
                    project.TenantId, project.WorkspaceId, project.ProjectId, id, findingId, pattern, revision,
                    patternKey, PatternVersion, target, BaselineId = baseline.Id,
                    Automation = (int)RemediationAutomationLevel.Manual, Status = (int)RemediationInstanceStatus.ChangeImplemented,
                    ApprovedUtc = Before.AddMinutes(1), ExecutedUtc = Before.AddMinutes(2), Applied, Before,
                });
            return id;
        }

        async Task<RemediationInstanceRecord> RequireInstanceAsync(Guid id) =>
            await persistedRows.TryGetByIdInScopeAsync(project, id)
            ?? throw new InvalidOperationException("The disposable SQL instance was not persisted.");

        Task<PortfolioEffectivenessResult> ReadAsync(Guid id, (Guid Id, string Hash) later)
        {
            PortfolioEffectivenessReview review = new(pin, planHash, PortfolioEffectivenessReader.ModeledImpactSha256(modeled),
                later.Id, later.Hash, [new(actionId, id)],
                [new(scenarioId, PortfolioExposureState.AbsentWithinCoverage, observationHash)]);
            return reader.ReadAsync(pin, graph, plan, modeled, review, PortfolioEffectivenessReader.ReviewSha256(review));
        }
    }

    private async Task SeedPrerequisitesAsync(ProjectScopeKey project, Guid findingId, Guid target,
        Guid pattern, Guid revision, string patternKey)
    {
        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.OperationalSecurityFindings
                (FindingId, TenantId, WorkspaceId, ProjectId, Provider, SourceSystem, SourceFindingId,
                 CloudResourceId, Title, FirstObservedUtc, LastObservedUtc, Status, PayloadHashSha256, CreatedUtc, UpdatedUtc)
            VALUES (@findingId, @TenantId, @WorkspaceId, @ProjectId, @Provider, N'fnd093-fixture', @SourceFindingId,
                    @target, N'Synthetic control', @Before, @Before, @OpenStatus, @PayloadHash, @Before, @Before);
            INSERT INTO dbo.RemediationPatterns
                (PatternId, TenantId, PatternKey, DisplayName, CurrentApprovedVersion, CreatedByActorKey, CreatedUtc, UpdatedUtc)
            VALUES (@pattern, @TenantId, @patternKey, N'Synthetic control', @PatternVersion, N'fixture-author', @Before, @Before);
            INSERT INTO dbo.RemediationPatternVersions
                (VersionId, PatternId, TenantId, Version, Status, ControlObjective, ContentJson,
                 AutomationLevel, AuthorActorKey, ApprovedByActorKey, ApprovedUtc, CreatedUtc, UpdatedUtc)
            VALUES (@revision, @pattern, @TenantId, @PatternVersion, @ApprovedStatus, N'Synthetic control',
                    @Content, @Automation, N'fixture-author', N'fixture-approver', @Before, @Before, @Before);
            """,
            new
            {
                project.TenantId, project.WorkspaceId, project.ProjectId, findingId, target, pattern, revision, patternKey,
                Provider = (int)CloudProvider.Azure, OpenStatus = (int)OperationalSecurityFindingStatus.Open,
                ApprovedStatus = (int)RemediationPatternStatus.Approved, SourceFindingId = findingId.ToString("N"),
                PayloadHash = Convert.FromHexString(Digest("synthetic baseline finding")), Before, PatternVersion,
                Content = """{"execution":{"verificationQueries":["property:reviewedControl=true"]}}""",
                Automation = (int)RemediationAutomationLevel.Manual,
            });
    }

    private static ScopeContext Context(ProjectScopeKey project) =>
        new() { TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId };

    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static T Strict<T>() where T : class => new Mock<T>(MockBehavior.Strict).Object;

    private static void AssertUnknown(PortfolioEffectivenessResult result)
    {
        Assert.Equal(PortfolioEffectivenessStatus.Inconclusive, result.Status);
        Assert.Empty(result.VerifiedActionReceipts);
        var scenario = Assert.Single(result.Scenarios);
        Assert.Equal(PortfolioObservedComparison.Unknown, scenario.Comparison);
        Assert.Null(scenario.ObservedEvidenceSha256);
    }
}
