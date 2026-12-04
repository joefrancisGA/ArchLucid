using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application;
using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Application.Replay.Historical;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class HistoricalCampaignCoordinatorTests
{
    [Fact]
    public async Task Admission_ranks_verified_exposure_and_uncertainty_and_is_idempotent_with_exact_scope()
    {
        var f = new Harness();
        Guid early = Guid.NewGuid();
        Guid critical = Guid.NewGuid();
        Guid unknown = Guid.NewGuid();
        f.Index.Setup(store => store.ReadAsync(f.Scope, Product.Authority, f.Defect.Signature, null, 16, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Page([new(early, Projection(early)), new(unknown, null)], null));
        f.Index.Setup(store => store.ReadAsync(f.Scope, Product.SecureNow, f.Defect.Signature, null, 16, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Page([new(critical, Projection(critical) with { Product = Product.SecureNow })], null));
        f.Authority.Setup(gate => gate.ReadPriorityAsync(f.Scope, f.Defect, It.IsAny<Product>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, HistoricalCampaign.Defect _, Product _, Guid id, CancellationToken _) =>
                new Priority(id == critical, id == early, id == early ? f.Clock.GetUtcNow().AddMinutes(30) : null));

        var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddHours(2), 3, 16);
        var plan = await f.Sut.AdmitAsync(f.Scope, request, CancellationToken.None);
        var retry = await f.Sut.AdmitAsync(f.Scope, request, CancellationToken.None);

        Assert.Equal([critical, early, unknown], plan.Items.Select(item => item.SourceId));
        Assert.Equal(ImpactState.UnknownLineage, plan.Items[2].Exposure);
        Assert.Equal(plan, retry);
        Assert.Single(f.AuditEvents, row => row.EventType == AuditEventTypes.HistoricalCampaignAdmitted);
        await Assert.ThrowsAsync<ConflictException>(() => f.Sut.AdmitAsync(f.Scope, request with { ItemLimit = 2 }, CancellationToken.None));
        var alien = ProjectScopeKey.Create(f.Scope.TenantId, f.Scope.WorkspaceId, Guid.NewGuid());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Sut.AdmitAsync(alien, request, CancellationToken.None));

        HistoricalImpactProjection.Source Projection(Guid id) => new(id, Product.Authority, new string('a', 64),
            [new("stage", RecordKind.StageOutput, true, [new(ComponentKind.Component, "shared", "v1", null, true)], [])]);
    }

    [Fact]
    public async Task One_item_batch_attempts_the_critical_correction_and_excludes_unaffected_sources()
    {
        var f = new Harness();
        Guid routine = Guid.NewGuid();
        Guid unaffected = Guid.NewGuid();
        Guid critical = Guid.NewGuid();
        f.Index.Setup(index => index.ReadAsync(f.Scope, Product.Authority, f.Defect.Signature, null, 16,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Page([new(routine, Projection(routine, "v1")), new(unaffected, Projection(unaffected, "v2")),
                new(critical, Projection(critical, "v1"))], null));
        f.Index.Setup(index => index.ReadAsync(f.Scope, Product.SecureNow, f.Defect.Signature, null, 16,
            It.IsAny<CancellationToken>())).ReturnsAsync(new Page([], null));
        // Explicitly enforce that "unaffected" sources are not queried for priority.
        // This makes the test robust even under loose mock behavior if the SUT starts probing more broadly.
        f.Authority
            .Setup(gate => gate.ReadPriorityAsync(f.Scope, f.Defect, Product.Authority, unaffected, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("ReadPriorityAsync must not be called for unaffected sources."));

        foreach (var candidate in new[] { routine, critical })
            f.Authority.Setup(gate => gate.ReadPriorityAsync(f.Scope, f.Defect, Product.Authority, candidate,
                It.IsAny<CancellationToken>())).ReturnsAsync(new Priority(candidate == critical, false, null));
        var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddHours(1), 2, 16);
        var plan = await f.Sut.AdmitAsync(f.Scope, request, CancellationToken.None);

        f.Authority.Verify(
            gate => gate.ReadPriorityAsync(f.Scope, f.Defect, Product.Authority, unaffected, It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.Equal([critical, routine], plan.Items.Select(item => item.SourceId));
        f.Authority.Setup(gate => gate.ResolveReplayAsync(f.Scope, plan, plan.Items[0], It.IsAny<CancellationToken>()))
            .ReturnsAsync((IHistoricalCampaignAuthority.SourceEvidence?)null);

        var batch = await f.Sut.RunBatchAsync(f.Scope, request.Id, 1, CancellationToken.None);
        Assert.Equal(new HistoricalCampaignCoordinator.Batch(1, 1, false), batch);
        Assert.Equal(plan.Items[0].Id, Assert.Single(f.Results).ItemId);
        f.Authority.Verify(gate => gate.ResolveReplayAsync(f.Scope, plan, plan.Items[0], It.IsAny<CancellationToken>()), Times.Once);
        f.Authority.Verify(gate => gate.ResolveReplayAsync(f.Scope, plan,
            It.Is<Item>(item => item.SourceId != critical), It.IsAny<CancellationToken>()), Times.Never);

        static HistoricalImpactProjection.Source Projection(Guid id, string version) => new(id, Product.Authority,
            new string('a', 64), [new("stage", RecordKind.StageOutput, true,
                [new(ComponentKind.Component, "shared", version, null, true)], [])]);
    }

    [Fact]
    public async Task Partial_batches_resume_without_reexecuting_completed_items_and_escalate_an_elapsed_deadline()
    {
        var f = new Harness();
        var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddMinutes(1), 3, 16);
        var a = new Item(Guid.NewGuid(), Product.Authority, Guid.NewGuid(), ImpactState.UnknownLineage,
            new(false, false, null), [], [], false);
        var b = a with { Id = Guid.NewGuid() };
        var c = a with { Id = Guid.NewGuid() };
        f.Plan = new(request, f.Defect, f.Actor, f.Clock.GetUtcNow(), [a, b, c], false, false);
        f.ContendedStage = a.Id.ToString("N");

        var first = await f.Sut.RunBatchAsync(f.Scope, request.Id, 2, CancellationToken.None);
        Assert.Equal(new HistoricalCampaignCoordinator.Batch(1, 2, false), first);
        Assert.Equal(b.Id, Assert.Single(f.Results).ItemId);
        Assert.Equal(Disposition.LineageUnresolved, f.Results[0].Disposition);

        f.ContendedStage = null;
        f.Clock.Advance(TimeSpan.FromMinutes(2));
        var second = await f.Sut.RunBatchAsync(f.Scope, request.Id, 3, CancellationToken.None);
        Assert.Equal(new HistoricalCampaignCoordinator.Batch(2, 0, true), second);
        Assert.All(f.Results.Where(row => row.ItemId != b.Id), row => Assert.Equal(Disposition.DeadlineExceeded, row.Disposition));
        Assert.Equal(3, f.AuditEvents.Count(row => row.EventType == AuditEventTypes.HistoricalCampaignItemEscalated));
        Assert.Equal(3, (await f.Sut.InspectAsync(f.Scope, request.Id, CancellationToken.None)).Results.Count);
        f.Authority.Verify(gate => gate.ResolveReplayAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<Plan>(), It.IsAny<Item>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Retains_a_separate_verified_output_only_with_governed_archive_authority(bool denyStorage)
    {
        var replay = new RecordedHistoricalReplayTests.Fixture(HistoricalReplayProduct.ArchLucid);
        var f = new Harness(replay);
        var correction = SelectiveHistoricalReplayTests.NewCorrection(replay.Approval);
        var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddMinutes(1), 1, 16);
        var item = new Item(Guid.NewGuid(), Product.Authority, replay.Grant.Run.RunId, ImpactState.ConfirmedExposure,
            new(true, true, null), ["authority"], ["agent"], false);
        var plan = new Plan(request, f.Defect, f.Actor, f.Clock.GetUtcNow(), [item], false, false);
        f.Plan = plan;
        var source = new IHistoricalCampaignAuthority.SourceEvidence(replay.Trust, replay.Descriptor, replay.Grant, replay.GovernedReader(),
            correction, new Dictionary<string, string> { [RecordedReplayRecipe.AuthorityStage] = "authority",
                [RecordedReplayRecipe.AgentStage] = "agent" });
        Guid reference = Guid.NewGuid();
        f.Authority.Setup(gate => gate.ResolveReplayAsync(f.Scope, plan, item, It.IsAny<CancellationToken>())).ReturnsAsync(source);
        f.Authority.Setup(gate => gate.RetainCorrectedOutputAsync(f.Scope, plan, item,
                It.Is<IHistoricalCampaignAuthority.SourceEvidence>(bound => bound.Trust == source.Trust && bound.Grant == source.Grant),
                It.IsAny<RecordedReplayWorkerOutput>(), It.Is<string>(hash => hash.Length == 64), It.IsAny<CancellationToken>()))
            .ReturnsAsync(denyStorage ? (Guid?)null : reference);

        var batch = await f.Sut.RunBatchAsync(f.Scope, request.Id, 1, CancellationToken.None);

        Assert.Equal(new HistoricalCampaignCoordinator.Batch(1, 0, false), batch);
        var result = Assert.Single(f.Results);
        Assert.Equal(denyStorage ? Disposition.HistoricalEvidenceUnavailable : Disposition.VerifiedRevalidation, result.Disposition);
        Assert.Equal(denyStorage ? null : reference.ToString("D"), result.OutputReference);
        if (!denyStorage)
            Assert.Equal([RecordedReplayRecipe.AgentStage], result.Reused);
        Assert.Equal(denyStorage, f.AuditEvents.Any(row => row.EventType == AuditEventTypes.HistoricalCampaignItemEscalated));
        f.Authority.VerifyAll();
    }

    [Fact]
    public async Task Retained_correction_links_to_original_snapshot_without_replacing_its_bytes()
    {
        var replay = new RecordedHistoricalReplayTests.Fixture(HistoricalReplayProduct.ArchLucid);
        var file = replay.Descriptor.Artifacts.Single(pin => pin.ArtifactId == "expected");
        var identity = new HistoricalArtifactIdentity(replay.Grant.Run, file.ArtifactId,
            file.Role, file.Schema, file.StageId, file.AttemptId);
        var original = replay.Bytes["expected"].ToArray();
        var changed = JsonNode.Parse(replay.ExpectedOutput.Final.GetRawText())!.AsObject();
        changed["confidence"] = 0.5;
        var replacement = JsonSerializer.SerializeToElement(changed);
        var stages = replay.ExpectedOutput.Stages.ToDictionary();
        stages[RecordedReplayRecipe.AuthorityStage] = replacement;
        replay.OnExecute = _ => new RecordedReplayWorkerOutput(stages, replacement);
        var f = new Harness(replay);
        var reader = replay.GovernedReader();
        var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddMinutes(1), 1, 16);
        var item = new Item(Guid.NewGuid(), Product.Authority, replay.Grant.Run.RunId, ImpactState.ConfirmedExposure,
            new(true, true, null), ["authority"], ["agent"], false);
        var plan = new Plan(request, f.Defect, f.Actor, f.Clock.GetUtcNow(), [item], false, false);
        f.Plan = plan;
        var correction = SelectiveHistoricalReplayTests.NewCorrection(replay.Approval);
        var source = new IHistoricalCampaignAuthority.SourceEvidence(replay.Trust, replay.Descriptor, replay.Grant,
            reader, correction, new Dictionary<string, string> { [RecordedReplayRecipe.AuthorityStage] = "authority",
                [RecordedReplayRecipe.AgentStage] = "agent" });
        var stored = new Dictionary<Guid, byte[]>();
        Guid correctedId = Guid.NewGuid();
        f.Authority.Setup(port => port.ResolveReplayAsync(f.Scope, plan, item, It.IsAny<CancellationToken>()))
            .ReturnsAsync(source);
        f.Authority.Setup(port => port.RetainCorrectedOutputAsync(f.Scope, plan, item,
                It.Is<IHistoricalCampaignAuthority.SourceEvidence>(bound => bound.Trust == source.Trust && bound.Grant == source.Grant),
                It.IsAny<RecordedReplayWorkerOutput>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, Plan _, Item _, IHistoricalCampaignAuthority.SourceEvidence _,
                RecordedReplayWorkerOutput output, string hash, CancellationToken _) =>
            {
                var bytes = JsonSerializer.SerializeToUtf8Bytes(output);
                Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(bytes)));
                stored.Add(correctedId, bytes);
                return (Guid?)correctedId;
            });

        await f.Sut.RunBatchAsync(f.Scope, request.Id, 1, CancellationToken.None);
        var record = Assert.Single((await f.Sut.InspectAsync(f.Scope, request.Id, CancellationToken.None)).Results);
        Assert.Equal(Disposition.VerifiedRevalidation, record.Disposition);
        Assert.Equal(correctedId.ToString("D"), record.OutputReference);
        Assert.Equal(replay.Trust.DescriptorSha256, record.DescriptorSha256);
        IHistoricalCampaignAuthority.SupersessionApproval? approval = null;
        f.Authority.Setup(port => port.ReadApprovedSuccessorAsync(f.Scope, request.Id, item.SourceId, correctedId,
                It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(approval));
        var comparison = await f.Sut.ReadVerifiedCorrectionAsync(f.Scope, request.Id, item.SourceId, CancellationToken.None);
        Assert.NotNull(comparison);
        Assert.Equal(item.SourceId, comparison.OriginalAssessmentId);
        Assert.Equal(correctedId, comparison.VerifiedCorrectionReference);
        Assert.Equal(record.DescriptorSha256, comparison.OriginalDescriptorSha256);
        Assert.Equal(record.CorrectedOutputSha256, comparison.CorrectedOutputSha256);
        Assert.False(comparison.IsApprovedSuccessor);
        Guid approvalId = Guid.NewGuid();
        approval = new(approvalId, f.Scope, request.Id, item.SourceId, correctedId, record.DescriptorSha256!,
            new string('b', 64), f.Clock.GetUtcNow());
        var differentOutput = await f.Sut.ReadVerifiedCorrectionAsync(f.Scope, request.Id, item.SourceId, CancellationToken.None);
        Assert.NotNull(differentOutput);
        Assert.False(differentOutput.IsApprovedSuccessor);
        approval = approval with { CorrectedOutputSha256 = record.CorrectedOutputSha256! };
        var approved = await f.Sut.ReadVerifiedCorrectionAsync(f.Scope, request.Id, item.SourceId, CancellationToken.None);
        Assert.NotNull(approved);
        Assert.True(approved.IsApprovedSuccessor);
        Assert.Equal(approvalId, approved.SupersessionApprovalId);
        Assert.Null(await f.Sut.ReadVerifiedCorrectionAsync(f.Scope, request.Id, Guid.NewGuid(), CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Sut.ReadVerifiedCorrectionAsync(
            ProjectScopeKey.Create(f.Scope.TenantId, f.Scope.WorkspaceId, Guid.NewGuid()), request.Id,
            item.SourceId, CancellationToken.None));
        var retained = JsonSerializer.Deserialize<RecordedReplayWorkerOutput>(stored[correctedId]);
        Assert.Equal(0.5, retained!.Final.GetProperty("confidence").GetDouble());

        var unchanged = await reader.OpenReadAsync(identity, CancellationToken.None);
        Assert.NotNull(unchanged);
        Assert.Equal(HistoricalArtifactAvailability.Exact, unchanged.Availability);
        await using var stream = unchanged.Content!;
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, CancellationToken.None);
        Assert.Equal(original, copy.ToArray());
        f.Authority.SetupSequence(gate => gate.AuthorizeAsync(f.Scope, f.Defect.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IHistoricalCampaignAuthority.AdmissionEvidence(f.Actor, f.Defect))
            .ReturnsAsync((IHistoricalCampaignAuthority.AdmissionEvidence?)null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Sut.ReadVerifiedCorrectionAsync(f.Scope, request.Id, item.SourceId, CancellationToken.None));
        f.Authority.Verify(port => port.ReadApprovedSuccessorAsync(f.Scope, request.Id, item.SourceId, correctedId,
            It.IsAny<CancellationToken>()), Times.Exactly(3));
        using var doc = JsonDocument.Parse(copy.ToArray());
        Assert.Equal(0.75, doc.RootElement.GetProperty("confidence").GetDouble());
    }

    [Theory]
    [InlineData("complete")]
    [InlineData("incomplete")]
    [InlineData("changed-during-read")]
    [InlineData("revoked-during-read")]
    [InlineData("foreign")]
    public async Task Correction_history_requires_current_complete_scoped_approved_archive_bindings(string scenario)
    {
        var f = new Harness();
        Guid original = Guid.NewGuid(), first = Guid.NewGuid(), second = Guid.NewGuid();
        string root = new string('a', 64), firstHash = new string('b', 64), secondHash = new string('c', 64);
        int calls = 0;
        var edges = new[] { Add(original, first, root, firstHash), Add(first, second, firstHash, secondHash) };
        var archive = new IHistoricalCampaignAuthority.CorrectionHistoryEvidence(
            scenario == "foreign" ? ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()) : f.Scope,
            original, root, "revision-1", scenario != "incomplete", edges);
        f.Authority.Setup(port => port.ReadApprovedHistoryAsync(f.Scope, original, It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult<IHistoricalCampaignAuthority.CorrectionHistoryEvidence?>(
                ++calls > 1 && scenario == "changed-during-read" ? archive with { EvidenceRevision = "revision-2" } : archive));

        var view = await f.Sut.ReadCorrectionHistoryAsync(f.Scope, original, CancellationToken.None);
        Assert.Equal(original, view.OriginalAssessmentId);
        if (scenario == "complete")
        {
            Assert.Equal("resolved", view.State);
            Assert.Equal(second, view.LatestAssessmentId);
            Assert.Equal(new[] { first, second }, view.Comparisons.Select(row => row.VerifiedCorrectionReference));
        }
        else
        {
            Assert.Equal("incomplete", view.State);
            Assert.Null(view.LatestAssessmentId);
            Assert.Empty(view.Comparisons);
        }
        Assert.Equal(scenario is "complete" or "changed-during-read" or "revoked-during-read" ? 2 : 1, calls);
        Assert.Empty(f.AuditEvents);

        IHistoricalCampaignAuthority.CorrectionHistoryEdge Add(Guid predecessor, Guid successor,
            string predecessorDigest, string outputDigest)
        {
            var item = new Item(Guid.NewGuid(), Product.Authority, predecessor, ImpactState.ConfirmedExposure,
                new(true, true, null), ["authority"], [], false);
            var request = new Request(Guid.NewGuid(), f.Defect.Id, f.Clock.GetUtcNow().AddMinutes(1), 1, 16);
            string descriptor = new('d', 64);
            var result = new Result(item.Id, Disposition.VerifiedRevalidation, "verified", f.Clock.GetUtcNow(), descriptor,
                "sha256:" + new string('e', 64), CorrectedOutputSha256: outputDigest, OutputReference: successor.ToString("D"));
            f.HistoryPlans.Add(request.Id, new(request, f.Defect, f.Actor, f.Clock.GetUtcNow(), [item], false, false));
            f.HistoryResults.Add(request.Id, [result]);
            var approval = new IHistoricalCampaignAuthority.SupersessionApproval(Guid.NewGuid(), f.Scope, request.Id,
                predecessor, successor, descriptor, outputDigest, f.Clock.GetUtcNow());
            f.Authority.Setup(port => port.ReadApprovedSuccessorAsync(f.Scope, request.Id, predecessor, successor,
                    It.IsAny<CancellationToken>()))
                .Returns(() => ValueTask.FromResult<IHistoricalCampaignAuthority.SupersessionApproval?>(
                    scenario == "revoked-during-read" && calls > 1 && predecessor == first ? null : approval));
            return new(request.Id, predecessor, predecessorDigest);
        }
    }

    private sealed class Harness
    {
        public ProjectScopeKey Scope { get; }
        public HistoricalCampaign.Defect Defect { get; } = new(Guid.NewGuid(), new(ComponentKind.Component, "shared", ["v1"], []),
            Severity.Critical, "corrected", new string('b', 64));
        public string Actor { get; }
        public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero));
        public Mock<IHistoricalCampaignAuthority> Authority { get; } = new(MockBehavior.Strict);
        public Mock<IHistoricalImpactStore> Index { get; } = new(MockBehavior.Strict);
        public HistoricalCampaignCoordinator Sut { get; }
        public Plan? Plan { get; set; }
        public string? ContendedStage { get; set; }
        public List<Result> Results { get; } = [];
        public Dictionary<Guid, Plan> HistoryPlans { get; } = [];
        public Dictionary<Guid, IReadOnlyList<Result>> HistoryResults { get; } = [];
        public List<AuditEvent> AuditEvents { get; } = [];

        public Harness(RecordedHistoricalReplayTests.Fixture? replay = null)
        {
            var fixture = replay ?? new RecordedHistoricalReplayTests.Fixture();
            Scope = replay is null ? ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()) : fixture.Grant.Run.Scope;
            Actor = replay is null ? "authorized-operator" : fixture.Grant.ActorId;
            var scope = new ScopeContext { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId };
            var provider = Mock.Of<IScopeContextProvider>(row => row.GetCurrentScope() == scope);
            var store = new Mock<IHistoricalCampaignStore>(MockBehavior.Strict);
            var checkpoints = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
            var transactions = new Mock<IArchLucidUnitOfWorkFactory>(MockBehavior.Strict);
            var audit = new Mock<IAuditService>(MockBehavior.Strict);
            Authority.Setup(gate => gate.AuthorizeAsync(Scope, Defect.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new IHistoricalCampaignAuthority.AdmissionEvidence(Actor, Defect));
            store.Setup(repo => repo.ReadAsync(Scope, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((ProjectScopeKey _, Guid id, CancellationToken _) => HistoryPlans.TryGetValue(id, out var pinned) ? pinned : Plan);
            store.Setup(repo => repo.ReadResultsAsync(Scope, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((ProjectScopeKey _, Guid id, CancellationToken _) => HistoryResults.TryGetValue(id, out var pinned) ? pinned : Results.ToArray());
            store.Setup(repo => repo.AdmitAsync(Scope, It.IsAny<Plan>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectScopeKey _, Plan plan, IArchLucidUnitOfWork _, CancellationToken _) =>
                {
                    Plan = plan;
                    return HistoricalCampaign.Admission.Created;
                });
            store.Setup(repo => repo.AppendAsync(Scope, It.IsAny<Guid>(), It.IsAny<Result>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectScopeKey _, Guid _, Result result, IArchLucidUnitOfWork _, CancellationToken _) =>
                {
                    Results.Add(result);
                    return true;
                });
            checkpoints.Setup(repo => repo.ClaimAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(), It.IsAny<Guid>(),
                    30, 3, It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey key, string version, Guid owner, int _, int _, CancellationToken _) =>
                    new AnalysisRecoveryClaim { State = "running", InputVersion = version, Fence = 1,
                        Owner = key.Stage == ContendedStage ? Guid.NewGuid() : owner });
            checkpoints.Setup(repo => repo.CompleteAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), 1,
                It.IsAny<string>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            transactions.Setup(factory => factory.CreateAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Mock.Of<IArchLucidUnitOfWork>());
            audit.Setup(port => port.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
                .Callback((AuditEvent row, IArchLucidUnitOfWork _, CancellationToken _) => AuditEvents.Add(row)).Returns(Task.CompletedTask);
            Sut = new HistoricalCampaignCoordinator(new HistoricalImpactQuery(Index.Object, provider), Authority.Object,
                store.Object, checkpoints.Object, transactions.Object, audit.Object, provider, fixture.Service(correction: SelectiveHistoricalReplayTests.NewCorrection(fixture.Approval)), Clock);
        }
    }
}
