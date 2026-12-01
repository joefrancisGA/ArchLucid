using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Graph;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Transactions;

using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class PreSealFindingConflictReviewTests
{
    [Fact]
    public async Task Only_a_durable_acceptance_of_the_current_evidence_can_resume_and_unrelated_failure_stays()
    {
        Fixture test = new();
        FindingEngineFailure unrelated = new()
        {
            Category = "Security", EngineType = "unavailable-engine", ExceptionType = "Unavailable", ErrorMessage = "Unavailable",
        };
        test.Snapshot.EngineFailures.Add(unrelated);

        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Assert.False(review.Accepted);
        Assert.Equal("retain existing rule", review.Evidence.Candidates[0].Recommendations.Single());
        Assert.Equal("change existing rule", review.Evidence.Candidates[1].Recommendations.Single());
        Assert.Equal("fixture:alternate", review.Evidence.Candidates[1].EvidenceReferences.Single());

        await Assert.ThrowsAsync<ConflictException>(() => test.Service.CanResumeAsync(test.Scope, test.Run.RunId, CancellationToken.None));
        await Assert.ThrowsAsync<ConflictException>(() => test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId,
            review.ConflictId, new string('0', 64), "evidence reviewed", "jwt:reviewer", CancellationToken.None));
        Assert.Empty(test.Events);
        Assert.True(await test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId, review.ConflictId,
            review.EvidenceRevision, "Retain the original recommendation after comparing both sources.", "jwt:reviewer", CancellationToken.None));
        Assert.True(await test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId, review.ConflictId,
            review.EvidenceRevision, "Retry", "jwt:reviewer", CancellationToken.None));
        Assert.Equal(review.EvidenceRevision, Assert.Single(test.Events).CorrelationId);
        Assert.Equal("jwt:reviewer", test.Events[0].ActorUserId);
        Assert.True(await test.Service.CanResumeAsync(test.Scope, test.Run.RunId, CancellationToken.None));

        var approved = await test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None);
        FindingsSnapshot published = PreSealFindingConflictReviewService.ForPublication(test.Snapshot, approved);

        Assert.NotEqual(test.Snapshot.FindingsSnapshotId, published.FindingsSnapshotId);
        Assert.Null(test.Run.FindingsSnapshotId);
        Assert.Equal("unavailable-engine", Assert.Single(published.EngineFailures).EngineType);
        Assert.Equal(2, test.Snapshot.EngineFailures.Count);
        Assert.Equal(FindingsSnapshotGenerationStatus.PartiallyComplete, published.GenerationStatus);
        var publishedMarker = Assert.Single(published.Findings, row => row.FindingType == FindingMergeReviewEvidence.ResolvedType);
        Assert.False(publishedMarker.Properties.ContainsKey(FindingMergeReviewEvidence.PropertyKey));
        Assert.Equal(review.EvidenceRevision, publishedMarker.Properties[FindingMergeReviewEvidence.ResolutionReceiptPropertyKey]);
        Assert.DoesNotContain(published.Findings, row => row.FindingId == "alternate");
        Assert.Single(test.Snapshot.Findings, row => row.FindingType == FindingMergeReviewEvidence.ConflictType);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("sealed")]
    [InlineData("superseded")]
    public async Task Refuses_out_of_scope_sealed_or_superseded_checkpoints(string condition)
    {
        Fixture test = new();
        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);

        switch (condition)
        {
            case "tenant": test.Run.TenantId = Guid.NewGuid(); break;
            case "workspace": test.Run.WorkspaceId = Guid.NewGuid(); break;
            case "project": test.Run.ScopeProjectId = Guid.NewGuid(); break;
            case "sealed": test.Run.GoldenManifestId = Guid.NewGuid(); break;
            default: test.Run.FindingsSnapshotId = Guid.NewGuid(); break;
        }

        Assert.Null(await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None));
        Assert.False(await test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId, review.ConflictId,
            review.EvidenceRevision, "must not be written", "jwt:reviewer", CancellationToken.None));
        Assert.Empty(test.Events);
    }

    [Fact]
    public async Task Missing_original_evidence_or_an_unavailable_audit_store_does_not_unlock_publication()
    {
        Fixture test = new();
        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        test.Audit.Setup(repository => repository.HasCommittedEventAsync(test.Key, AuditEventTypes.PreSealFindingConflictAccepted,
            review.EvidenceRevision, It.IsAny<CancellationToken>())).ReturnsAsync((bool?)null);

        await Assert.ThrowsAsync<ConflictException>(() => test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId,
            review.ConflictId, review.EvidenceRevision, "receipt cannot be verified", "jwt:reviewer", CancellationToken.None));
        await Assert.ThrowsAsync<ConflictException>(() => test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None));

        test.Snapshot.Findings.Single(row => row.FindingId == review.ConflictId).Properties
            .Remove(FindingMergeReviewEvidence.PropertyKey);
        await Assert.ThrowsAsync<ConflictException>(() => test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None));
    }

    [Theory]
    [InlineData("blank citation")]
    [InlineData("missing alternate summary")]
    [InlineData("wrong alternate engine")]
    [InlineData("duplicate alternate summary")]
    public async Task Missing_or_mismatched_candidate_provenance_cannot_be_approved(string fault)
    {
        Fixture test = new();
        var valid = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Finding marker = Assert.Single(test.Snapshot.Findings, row => row.FindingId == valid.ConflictId);
        WithheldFindingSummary alternate = Assert.Single(test.Snapshot.WithheldFindings);
        switch (fault)
        {
            case "blank citation":
                FindingMergeReviewCandidate[] candidates = valid.Evidence.Candidates.ToArray();
                candidates[1] = candidates[1] with { EvidenceReferences = ["fixture:alternate", " "] };
                marker.Properties[FindingMergeReviewEvidence.PropertyKey] =
                    (valid.Evidence with { Candidates = candidates }).ToJson();
                break;
            case "missing alternate summary":
                test.Snapshot.WithheldFindings.Clear();
                break;
            case "wrong alternate engine":
                alternate.OriginEngineType = "wrong-engine";
                break;
            case "duplicate alternate summary":
                test.Snapshot.WithheldFindings.Add(alternate);
                break;
        }

        Assert.Empty((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        await Assert.ThrowsAsync<ConflictException>(() => test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId,
            valid.ConflictId, valid.EvidenceRevision, "must not be written", "jwt:reviewer", CancellationToken.None));
        await Assert.ThrowsAsync<ConflictException>(() =>
            test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None));
        Assert.Empty(test.Events);
    }

    [Fact]
    public async Task Typed_differences_preserve_severity_and_do_not_make_the_more_severe_source_authoritative()
    {
        Guid package = Guid.NewGuid();
        Fixture test = new((primary, alternate) =>
        {
            primary.Severity = FindingSeverity.Warning;
            primary.EvidencePackageId = package;
            alternate.Severity = FindingSeverity.Critical;
            alternate.FindingType = "ProviderControl";
            alternate.EvidencePackageId = Guid.NewGuid();
        });

        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Assert.Equal(
            [PreSealFindingConflictReviewService.ConflictDifference.Severity,
             PreSealFindingConflictReviewService.ConflictDifference.Remediation,
             PreSealFindingConflictReviewService.ConflictDifference.FindingType,
             PreSealFindingConflictReviewService.ConflictDifference.EvidenceReferences,
             PreSealFindingConflictReviewService.ConflictDifference.EvidencePackage],
            review.Differences);
        Assert.Equal("primary", review.Evidence.PrimaryFindingId);
        Assert.Equal(FindingSeverity.Warning, review.Evidence.Candidates[0].Severity);
        Assert.Equal(package, review.Evidence.Candidates[0].SourceContext!.EvidencePackageId);
        Assert.Equal(FindingSeverity.Critical, review.Evidence.Candidates[1].Severity);
        Assert.Equal("ProviderControl", review.Evidence.Candidates[1].SourceContext!.FindingType);
        Assert.Empty(test.Events);

        Assert.True(await test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId,
            review.ConflictId, review.EvidenceRevision, "Reviewed both sources.", "jwt:reviewer", CancellationToken.None));
        var approved = await test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None);
        FindingsSnapshot published = PreSealFindingConflictReviewService.ForPublication(test.Snapshot, approved);
        Assert.Equal(FindingSeverity.Warning, Assert.Single(published.Findings, row => row.FindingId == "primary").Severity);
        Assert.DoesNotContain(published.Findings, row => row.FindingId == "alternate");

        Finding primary = Assert.Single(test.Snapshot.Findings, row => row.FindingId == "primary");
        primary.EvidencePackageId = Guid.NewGuid();
        Assert.Empty((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        await Assert.ThrowsAsync<ConflictException>(() =>
            test.Service.RequireApprovalsAsync(test.Key, test.Snapshot, CancellationToken.None));
    }

    [Fact]
    public async Task Citation_order_is_not_a_provenance_difference_but_action_order_is_a_conflict()
    {
        Fixture test = new((primary, alternate) =>
        {
            primary.RecommendedActions = ["first", "second"];
            alternate.RecommendedActions = ["second", "first"];
            primary.EvidenceRefs = ["fixture:one", "fixture:two"];
            alternate.EvidenceRefs = ["fixture:two", "fixture:one"];
        });

        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Assert.Equal(PreSealFindingConflictReviewService.ConflictDifference.Remediation, Assert.Single(review.Differences));
    }

    [Fact]
    public async Task Legacy_draft_keeps_the_exact_receipt_revision_without_source_context()
    {
        Fixture test = new();
        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Finding marker = Assert.Single(test.Snapshot.Findings, row => row.FindingId == review.ConflictId);
        // Construct the old wire shape independently, including its original field order.
        var legacyEvidence = new
        {
            review.Evidence.PrimaryFindingId,
            Candidates = review.Evidence.Candidates.Select(item => new
            {
                item.FindingId, item.Engine, item.Severity, item.Title, item.Rationale,
                item.Recommendations, item.EvidenceReferences, item.RelatedNodeIds,
            }).ToArray(),
        };
        string legacyJson = JsonSerializer.Serialize(legacyEvidence);
        marker.Properties[FindingMergeReviewEvidence.PropertyKey] = legacyJson;
        string oldRevision = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Protocol = "authority-preseal-review-v1",
            scope = test.Key,
            test.Snapshot.RunId,
            test.Snapshot.FindingsSnapshotId,
            marker.FindingId,
            marker.Category,
            ErrorMessage = Assert.Single(test.Snapshot.EngineFailures).ErrorMessage,
            Evidence = legacyEvidence,
        })));
        test.Events.Add(new AuditEvent { CorrelationId = oldRevision });

        var legacyReview = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        Assert.Equal(legacyJson, legacyReview.Evidence.ToJson());
        Assert.Equal(oldRevision, legacyReview.EvidenceRevision);
        Assert.NotEqual(review.EvidenceRevision, legacyReview.EvidenceRevision);
        Assert.All(legacyReview.Evidence.Candidates, item => Assert.Null(item.SourceContext));
        Assert.Contains(PreSealFindingConflictReviewService.ConflictDifference.Remediation, legacyReview.Differences);
        Assert.True(legacyReview.Accepted);
        Assert.True(await test.Service.CanResumeAsync(test.Scope, test.Run.RunId, CancellationToken.None));
    }

    [Fact]
    public async Task Duplicate_marker_identity_never_looks_approvable()
    {
        Fixture test = new();
        var review = Assert.Single((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        test.Snapshot.Findings.Add(new Finding { FindingId = review.ConflictId });
        Assert.Empty((await test.Service.ListAsync(test.Scope, test.Run.RunId, CancellationToken.None))!);
        await Assert.ThrowsAsync<ConflictException>(() => test.Service.AcceptPrimaryAsync(test.Scope, test.Run.RunId,
            review.ConflictId, review.EvidenceRevision, "must not be written", "jwt:reviewer", CancellationToken.None));
        Assert.Empty(test.Events);
    }

    [Fact]
    public async Task Recovery_waits_without_a_publish_attempt_and_resumes_using_the_reviewed_draft()
    {
        Fixture test = new();
        Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
        var scope = test.Scope;
        var run = test.Run;
        var findingsKey = new AnalysisRecoveryStageKey(test.Key, "authority", run.RunId, "findings");
        var draftRef = PreSealFindingConflictReviewService.DraftReference(test.Snapshot.FindingsSnapshotId);
        var publishKey = new AnalysisRecoveryStageKey(test.Key, "authority", run.RunId, "seal_and_publish");

        checkpoints.Setup(repository => repository.ClaimAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(),
            It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, string version, Guid owner, int _, int _, CancellationToken _) =>
                key.Stage switch
                {
                    "context_ingestion" => new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = run.ContextSnapshotId!.Value.ToString("D") },
                    "graph" => new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = run.GraphSnapshotId!.Value.ToString("D") },
                    "findings" => new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = draftRef },
                    _ => new AnalysisRecoveryClaim { State = "running", InputVersion = version, Owner = owner, Fence = 1 },
                });

        Mock<IContextSnapshotRepository> contexts = new();
        contexts.Setup(repository => repository.GetByIdAsync(scope.ToReadScope(), run.ContextSnapshotId!.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextSnapshot { SnapshotId = run.ContextSnapshotId!.Value });
        Mock<IGraphSnapshotRepository> graphs = new();
        graphs.Setup(repository => repository.GetByIdAsync(scope, run.GraphSnapshotId!.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GraphSnapshot { GraphSnapshotId = run.GraphSnapshotId!.Value });
        var hydrator = new AuthorityPipelineStageContextHydrator(contexts.Object, graphs.Object, Mock.Of<IFindingsSnapshotRepository>(),
            Mock.Of<IDecisionTraceRepository>(), Mock.Of<IGoldenManifestRepository>(), Mock.Of<IArtifactBundleRepository>());

        Mock<IAuthorityPipelineFindingsStage> findingsStage = new(MockBehavior.Strict);
        findingsStage.Setup(stage => stage.PersistPreparedFindingsAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Callback((AuthorityPipelineContext context, CancellationToken _) =>
            {
                Assert.Empty(context.FindingsSnapshot!.EngineFailures);
                Assert.Equal(FindingsSnapshotGenerationStatus.Complete, context.FindingsSnapshot.GenerationStatus);
                Assert.NotEqual(test.Snapshot.FindingsSnapshotId, context.FindingsSnapshot.FindingsSnapshotId);
                context.Run.FindingsSnapshotId = context.FindingsSnapshot.FindingsSnapshotId;
            }).Returns(Task.CompletedTask);
        Mock<IAuthorityPipelineArtifactsStage> artifacts = new();
        Guid manifestId = Guid.NewGuid();
        artifacts.Setup(stage => stage.ExecuteAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Callback(() => run.GoldenManifestId = manifestId).Returns(Task.CompletedTask);

        var executor = new AuthorityPipelineStagesExecutor(Mock.Of<IAuthorityPipelineContextIngestionStage>(),
            Mock.Of<IAuthorityPipelineGraphStage>(), findingsStage.Object, Mock.Of<IAuthorityPipelineDecisioningStage>(),
            artifacts.Object, hydrator, Mock.Of<IRunGovernanceScopePinService>(), Mock.Of<IRunStageOutcomesRepository>(),
            NullLogger<AuthorityPipelineStagesExecutor>.Instance);

        Mock<IArchLucidUnitOfWorkFactory> transactions = new(MockBehavior.Strict);
        Mock<IArchLucidUnitOfWork> unit = new();
        transactions.Setup(factory => factory.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unit.Object);
        checkpoints.Setup(repository => repository.IsCurrentAsync(findingsKey, It.IsAny<string>(), draftRef, unit.Object,
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        checkpoints.Setup(repository => repository.CompleteAsync(publishKey, It.IsAny<Guid>(), 1, manifestId.ToString("D"),
            unit.Object, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integration = new();
        integration.SetupGet(item => item.CurrentValue).Returns(new IntegrationEventsOptions());
        var recovery = new AuthorityRecoveryPipeline(checkpoints.Object, transactions.Object, executor, test.Options,
            TimeProvider.System, NullLogger<AuthorityRecoveryPipeline>.Instance, integration.Object,
            conflictReview: test.Service, reviewDrafts: test.Drafts);

        using var budget = new AnalysisExecutionBudget(test.Options.CurrentValue, TimeProvider.System,
            TimeSpan.FromMinutes(1), CancellationToken.None);
        AuthorityPipelineContext Context() => new()
        {
            Scope = scope, Run = run, Request = new ContextIngestionRequest(),
            ExecutionBudget = budget, UnitOfWork = unit.Object, UsesDurableRecovery = true,
        };
        await Assert.ThrowsAsync<ConflictException>(() => recovery.ExecuteAsync(Context(),
            (_, _) => throw new InvalidOperationException("A checkpointed run must not regenerate inputs."),
            (_, _) => throw new InvalidOperationException("Unreviewed findings cannot publish."), CancellationToken.None));
        checkpoints.Verify(repository => repository.ClaimAsync(publishKey, It.IsAny<string>(), It.IsAny<Guid>(),
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Null(run.FindingsSnapshotId);
        Assert.Null(run.GoldenManifestId);

        var review = Assert.Single((await test.Service.ListAsync(scope, run.RunId, CancellationToken.None))!);
        Assert.True(await test.Service.AcceptPrimaryAsync(scope, run.RunId, review.ConflictId, review.EvidenceRevision,
            "The retained finding is supported by the pinned evidence.", "jwt:reviewer", CancellationToken.None));

        ConflictException redelivery = await Assert.ThrowsAsync<ConflictException>(() => recovery.ExecuteAsync(Context(),
            (_, _) => throw new InvalidOperationException("A checkpointed run must not regenerate inputs."),
            (_, _) => throw new InvalidOperationException("Approval alone cannot publish."), CancellationToken.None));
        Assert.Equal(PreSealFindingConflictReviewService.AwaitingReviewCode, redelivery.Code);
        checkpoints.Verify(repository => repository.ClaimAsync(publishKey, It.IsAny<string>(), It.IsAny<Guid>(),
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

        RunRecord completed = await recovery.ExecuteAsync(Context(),
            (_, _) => throw new InvalidOperationException("A checkpointed run must not regenerate inputs."),
            (_, _) => Task.FromResult(run), CancellationToken.None, resumeApprovedPreSealReview: true);
        Assert.Equal(manifestId, completed.GoldenManifestId);
        Assert.NotNull(completed.FindingsSnapshotId);
        findingsStage.Verify(stage => stage.PersistPreparedFindingsAsync(It.IsAny<AuthorityPipelineContext>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private sealed class Fixture
    {
        public ScopeContext Scope { get; } = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
        };
        public ProjectScopeKey Key => ProjectScopeKey.From(Scope);
        public RunRecord Run { get; }
        public FindingsSnapshot Snapshot { get; }
        public List<AuditEvent> Events { get; } = [];
        public Mock<IAuditRepository> Audit { get; } = new(MockBehavior.Strict);
        public PreSealFindingConflictReviewService Service { get; }
        public IOptionsMonitor<AnalysisStageExecutionOptions> Options { get; }
        public IAuthorityFindingsReviewDraftRepository Drafts { get; }

        public Fixture(Action<Finding, Finding>? configure = null)
        {
            Finding primary = Candidate("primary", "engine-a", "retain existing rule");
            Finding alternate = Candidate("alternate", "engine-b", "change existing rule");
            configure?.Invoke(primary, alternate);
            Snapshot = new()
            {
                RunId = Guid.NewGuid(), FindingsSnapshotId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid(),
                GraphSnapshotId = Guid.NewGuid(), GenerationStatus = FindingsSnapshotGenerationStatus.PartiallyComplete,
                Findings = [primary],
            };
            FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(Snapshot, [alternate], TimeProvider.System);
            var marker = Assert.Single(Snapshot.Findings, row => row.FindingType == FindingMergeReviewEvidence.ConflictType);
            Assert.False(marker.Properties.ContainsKey(FindingMergeReviewEvidence.PropertyKey));
            FindingsSnapshotAuthorityMerger.PreparePreSealReviewDraft(Snapshot);
            Run = new()
            {
                RunId = Snapshot.RunId, ContextSnapshotId = Snapshot.ContextSnapshotId,
                GraphSnapshotId = Snapshot.GraphSnapshotId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
            };
            Mock<IRunRepository> runs = new();
            runs.Setup(repository => repository.GetByIdAsync(Scope, Run.RunId, It.IsAny<CancellationToken>())).ReturnsAsync(Run);
            Mock<IAuthorityFindingsReviewDraftRepository> drafts = new();
            drafts.Setup(repository => repository.ReadAsync(Key, Run.RunId, Snapshot.FindingsSnapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Snapshot);
            Mock<IAnalysisRecoveryRepository> checkpoints = new();
            checkpoints.Setup(repository => repository.ReadAsync(new AnalysisRecoveryStageKey(Key, "authority", Run.RunId, "findings"),
                It.IsAny<CancellationToken>())).ReturnsAsync(new AnalysisRecoveryClaim
                {
                    State = "succeeded", ResultReference = PreSealFindingConflictReviewService.DraftReference(Snapshot.FindingsSnapshotId),
                });
            Audit.Setup(repository => repository.HasCommittedEventAsync(Key, AuditEventTypes.PreSealFindingConflictAccepted,
                It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(
                (ProjectScopeKey _, string _, string revision, CancellationToken _) => Events.Exists(entry => entry.CorrelationId == revision));
            Mock<IAuditService> writer = new();
            writer.Setup(repository => repository.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
                .Callback((AuditEvent item, CancellationToken _) => Events.Add(item)).Returns(Task.CompletedTask);
            Mock<IOptionsMonitor<AnalysisStageExecutionOptions>> options = new();
            options.SetupGet(item => item.CurrentValue).Returns(new AnalysisStageExecutionOptions
            {
                EnableDurableAuthorityRecovery = true, EnablePreSealFindingConflictReview = true,
            });
            Options = options.Object;
            Drafts = drafts.Object;
            Service = new PreSealFindingConflictReviewService(runs.Object, Audit.Object, writer.Object, options.Object,
                TimeProvider.System, NullLogger<PreSealFindingConflictReviewService>.Instance, checkpoints.Object, drafts.Object);
        }

        private static Finding Candidate(string id, string engine, string recommendation) => new()
        {
            FindingId = id, FindingType = "Control", EngineType = engine, Category = "Security",
            PolicyRuleId = "fixture-rule", Title = "Review exposure", Rationale = "Existing rule differs",
            Severity = FindingSeverity.Critical, RecommendedActions = [recommendation], EvidenceRefs = [$"fixture:{id}"],
        };
    }
}
