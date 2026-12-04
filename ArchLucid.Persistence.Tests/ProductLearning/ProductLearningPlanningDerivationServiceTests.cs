using ArchLucid.Contracts.Abstractions.ProductLearning;
using ArchLucid.Contracts.ProductLearning;
using ArchLucid.Contracts.ProductLearning.Planning;
using ArchLucid.Retrieval.ProductLearning;

namespace ArchLucid.Persistence.Tests.ProductLearning;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
[Trait("ChangeSet", "59R")]
public sealed class ProductLearningPlanningDerivationServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Theme_key_dedupe_recognizes_old_values_at_a_Unicode_boundary(bool titleFallback)
    {
        int cap = ProductLearningPlanningRepositoryValidation.MaxThemeKeyLength;
        string prefix = new('x', titleFallback ? cap - 16 : cap - 1);
        string raw = prefix + "𠀀tail";

        (string key, string? legacyKey) = ProductLearningPlanningDerivationService.NormalizeThemeKey(
            titleFallback ? null : raw, null, titleFallback ? raw : "not used");

        Assert.Equal(titleFallback ? "opp:title:" + prefix : prefix, key);
        Assert.Equal(key + '\uD840', legacyKey);
        Assert.True(ProductLearningPlanningDerivationService.ContainsThemeKey(
            new HashSet<string>(StringComparer.Ordinal) { key }, key, legacyKey));
        Assert.True(ProductLearningPlanningDerivationService.ContainsThemeKey(
            new HashSet<string>(StringComparer.Ordinal) { legacyKey! }, key, legacyKey));
        Assert.True(ProductLearningPlanningDerivationService.ContainsThemeKey(
            new HashSet<string>(StringComparer.Ordinal) { key + '\uFFFD' }, key, legacyKey));
        Assert.False(ProductLearningPlanningDerivationService.ContainsThemeKey(
            new HashSet<string>(StringComparer.Ordinal) { "different" }, key, legacyKey));
    }

    [Fact]
    public async Task MaterializeFromRankedOpportunitiesAsync_inserts_theme_plan_and_signal_links()
    {
        InMemoryProductLearningPilotSignalRepository pilot = new();

        DateTime utc = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc);

        await pilot.InsertAsync(
                Signal(ProductLearningDispositionValues.Rejected, "bad-pattern", "run-1", utc),
                CancellationToken.None);

        await pilot.InsertAsync(
                Signal(ProductLearningDispositionValues.NeedsFollowUp, "bad-pattern", "run-2",
                    utc.AddMinutes(1)),
                CancellationToken.None);

        ProductLearningPlanningDerivationService svc = CreateService(pilot);

        ProductLearningPlanningMaterializeResult first =
            await svc.MaterializeFromRankedOpportunitiesAsync(
                    Scope(),
                    TriageOptions(),
                    "actor-dev",
                    5,
                    CancellationToken.None)
                ;

        first.ThemesInserted.Should().Be(1);

        first.PlansInserted.Should().Be(1);

        first.SkippedExistingThemeKeys.Should().Be(0);

        first.SignalLinksInserted.Should().Be(2);

        ProductLearningPlanningMaterializeResult second =
            await svc.MaterializeFromRankedOpportunitiesAsync(
                    Scope(),
                    TriageOptions(),
                    "actor-dev",
                    5,
                    CancellationToken.None)
                ;

        second.ThemesInserted.Should().Be(0);

        second.SkippedExistingThemeKeys.Should().BeGreaterThan(0);

        second.SignalLinksInserted.Should().Be(0);
    }

    [Fact]
    public async Task MaterializeFromRankedOpportunitiesAsync_surfaces_retrieval_citations_from_contributor()
    {
        InMemoryProductLearningPilotSignalRepository pilot = new();

        DateTime utc = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc);

        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.Rejected, "bad-pattern", "run-1", utc),
            CancellationToken.None);

        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.NeedsFollowUp, "bad-pattern", "run-2", utc.AddMinutes(1)),
            CancellationToken.None);

        Guid retrievalSignalId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        RecordingPlanningRetrievalContributor retrieval = new(
        [
            new PlanningRetrievalCitation
            {
                SignalId = retrievalSignalId,
                ThemeKey = "pattern:bad-pattern",
                Snippet = "Prior pilot signal",
            },
        ]);

        ProductLearningPlanningDerivationService svc = CreateService(pilot, retrieval);

        ProductLearningPlanningMaterializeResult result =
            await svc.MaterializeFromRankedOpportunitiesAsync(
                Scope(),
                TriageOptions(),
                "actor-dev",
                5,
                CancellationToken.None);

        result.RetrievalCitations.Should().ContainSingle();
        result.RetrievalCitations[0].SignalId.Should().Be(retrievalSignalId);
        retrieval.IndexCalls.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Materialize_creates_the_plan_even_when_new_theme_is_outside_the_recent_list()
    {
        InMemoryProductLearningPilotSignalRepository pilot = new();
        InMemoryProductLearningPlanningRepository planning = new();
        ProductLearningScope scope = Scope();
        DateTime newerUtc = DateTime.UtcNow.AddDays(1);

        for (int i = 0; i < 50; i++)
        {
            await planning.InsertThemeAsync(new ProductLearningImprovementThemeRecord
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                ThemeKey = $"existing-{i}",
                Title = "Existing theme",
                Summary = "Already in the backlog.",
                AffectedArtifactTypeOrWorkflowArea = "Review",
                SeverityBand = "Low",
                DerivationRuleVersion = "fixture",
                CreatedUtc = newerUtc,
            }, CancellationToken.None);
        }

        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.Rejected, "bad-pattern", "run-1", newerUtc.AddDays(-2)),
            CancellationToken.None);
        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.NeedsFollowUp, "bad-pattern", "run-2", newerUtc.AddDays(-2)),
            CancellationToken.None);

        ProductLearningPlanningDerivationService svc = CreateService(pilot, planningRepository: planning);
        ProductLearningPlanningMaterializeResult result = await svc.MaterializeFromRankedOpportunitiesAsync(
            scope, TriageOptions(), "actor-dev", 1, CancellationToken.None);

        result.ThemesInserted.Should().Be(1);
        result.PlansInserted.Should().Be(1);
        result.SignalLinksInserted.Should().Be(2);
        IReadOnlyList<ProductLearningImprovementPlanRecord> plans = await planning.ListPlansAsync(scope, 1, CancellationToken.None);
        ProductLearningImprovementPlanRecord plan = plans.Should().ContainSingle().Which;
        (await planning.GetThemeAsync(plan.ThemeId, scope, CancellationToken.None)).Should().NotBeNull();
        (await planning.ListPlanSignalLinksAsync(plan.PlanId, scope, CancellationToken.None)).Should().HaveCount(2);
    }

    [Theory]
    [InlineData(239, "\U0001F642", "")]
    [InlineData(239, "e\u0301", "")]
    [InlineData(238, "👩‍💻", "")]
    [InlineData(238, "e\u0301", "e\u0301")]
    public async Task Materialize_clips_citations_at_a_display_character_boundary(
        int prefixLength, string grapheme, string expectedSuffix)
    {
        InMemoryProductLearningPilotSignalRepository pilot = new();
        DateTime utc = new(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc);
        string prefix = new('x', prefixLength);
        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.Rejected, "bad-pattern", "run-1", utc)
                with { CommentShort = prefix + grapheme + " suffix" },
            CancellationToken.None);
        await pilot.InsertAsync(
            Signal(ProductLearningDispositionValues.NeedsFollowUp, "bad-pattern", "run-2", utc.AddMinutes(1)),
            CancellationToken.None);

        ProductLearningPlanningMaterializeResult result = await CreateService(pilot)
            .MaterializeFromRankedOpportunitiesAsync(Scope(), TriageOptions(), "actor-dev", 1, CancellationToken.None);

        result.Citations.Where(c => c.CommentSnippet is not null).Should().ContainSingle()
            .Which.CommentSnippet.Should().Be(prefix + expectedSuffix);
    }

    private static ProductLearningPlanningDerivationService CreateService(
        InMemoryProductLearningPilotSignalRepository pilot,
        IProductLearningPlanningRetrievalContributor? retrievalContributor = null,
        InMemoryProductLearningPlanningRepository? planningRepository = null)
    {
        ProductLearningFeedbackAggregationService aggregation = new(pilot);

        ProductLearningImprovementOpportunityService opportunityService = new();

        InMemoryProductLearningPlanningRepository planning = planningRepository ?? new();


        return new ProductLearningPlanningDerivationService(
            aggregation,
            opportunityService,
            pilot,
            planning,
            retrievalContributor ?? new NullProductLearningPlanningRetrievalContributor());
    }

    private sealed class RecordingPlanningRetrievalContributor(
        IReadOnlyList<PlanningRetrievalCitation> citations) : IProductLearningPlanningRetrievalContributor
    {
        public int IndexCalls
        {
            get;
            private set;
        }

        public Task IndexPilotSignalsAsync(
            ProductLearningScope scope,
            IReadOnlyList<ProductLearningPilotSignalRecord> signals,
            CancellationToken cancellationToken)
        {
            IndexCalls++;

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PlanningRetrievalCitation>> RetrievePriorsForOpportunityAsync(
            ProductLearningScope scope,
            ImprovementOpportunity opportunity,
            CancellationToken cancellationToken) =>
            Task.FromResult(citations);
    }


    private static ProductLearningScope Scope()
    {


        return new ProductLearningScope
        {


            TenantId = TenantId,


            WorkspaceId = WorkspaceId,


            ProjectId = ProjectId

        };


    }


    private static ProductLearningTriageOptions TriageOptions()
    {


        return new ProductLearningTriageOptions

        {


            MinSignalsPerAggregate = 2,


            MinAggregateBadScoreForOpportunity = 2,

            MinNegativeOutcomesOnArtifactTrend = 99,


            MaxImprovementOpportunities = 10,


            MaxTriageQueueItems = 10,


            MinCommentOccurrencesForTriageQueue = 99

        };


    }

    private static ProductLearningPilotSignalRecord Signal(string disposition, string patternKey, string runId,
        DateTime recordedUtc)
    {


        return new ProductLearningPilotSignalRecord


        {


            TenantId = TenantId,


            WorkspaceId = WorkspaceId,


            ProjectId = ProjectId,


            SubjectType = ProductLearningSubjectTypeValues.RunOutput,


            Disposition = disposition,


            PatternKey = patternKey,


            ArchitectureRunId = runId,

            RecordedUtc = recordedUtc,

        };


    }


}
