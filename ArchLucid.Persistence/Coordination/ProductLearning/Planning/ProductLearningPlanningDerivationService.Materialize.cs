using ArchLucid.Contracts.Abstractions.ProductLearning;
using ArchLucid.Contracts.ProductLearning;
using ArchLucid.Contracts.ProductLearning.Planning;

namespace ArchLucid.Persistence.Coordination.ProductLearning.Planning;

public sealed partial class ProductLearningPlanningDerivationService
{
    /// <inheritdoc />
    public async Task<ProductLearningPlanningMaterializeResult> MaterializeFromRankedOpportunitiesAsync(
        ProductLearningScope scope,
        ProductLearningTriageOptions options,
        string? createdByUserId,
        int maxPlansToCreate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        ArgumentNullException.ThrowIfNull(options);

        int cap = Math.Clamp(maxPlansToCreate, 1, 50);

        ProductLearningAggregationSnapshot snapshot =
            await aggregationService.GetSnapshotAsync(scope, options, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ImprovementOpportunity> opportunities =
            await opportunityService
                .BuildRankedOpportunitiesAsync(snapshot, options, cancellationToken)
                .ConfigureAwait(false);

        IReadOnlyList<ProductLearningImprovementThemeRecord> existingThemes =
            await planningRepository
                .ListThemesAsync(scope, MaxTakeThemeKeysPrefetch, cancellationToken)
                .ConfigureAwait(false);

        HashSet<string> existingKeys =
            existingThemes.Select(static t => t.ThemeKey).ToHashSet(StringComparer.Ordinal);

        IReadOnlyList<ProductLearningPilotSignalRecord> hydrated =
            await HydratePilotSignalsForScopeAsync(signalRepository, scope, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ProductLearningPilotSignalRecord> scopedSignals = hydrated
            .Where(r =>
                options.SinceUtc is null ||
                r.RecordedUtc >= options.SinceUtc.Value)
            .ToList();

        await _retrievalContributor
            .IndexPilotSignalsAsync(scope, scopedSignals, cancellationToken)
            .ConfigureAwait(false);

        int themesInserted = 0;

        int plansInserted = 0;

        int skippedExisting = 0;

        int signalLinksInserted = 0;

        List<PlanningMaterializeCitation> citations = [];

        List<PlanningRetrievalCitation> retrievalCitations = [];

        foreach (ImprovementOpportunity opportunity in opportunities)
        {
            if (themesInserted >= cap)
                break;

            (string themeKey, string? legacyThemeKey) =
                NormalizeThemeKey(opportunity.SourceAggregateKey, opportunity.PatternKey, opportunity.Title);

            if (ContainsThemeKey(existingKeys, themeKey, legacyThemeKey))

            {
                skippedExisting++;

                continue;
            }

            ProductLearningImprovementThemeRecord themeRecord = BuildTheme(scope, themeKey, opportunity, createdByUserId);

            await planningRepository.InsertThemeAsync(themeRecord, cancellationToken).ConfigureAwait(false);

            // Both repositories preserve nonempty IDs supplied to the insert.
            ProductLearningImprovementPlanRecord planRecord =
                BuildPlan(scope, themeRecord.ThemeId, opportunity, createdByUserId);

            await planningRepository.InsertPlanAsync(planRecord, cancellationToken).ConfigureAwait(false);

            (int linked, IReadOnlyList<PlanningMaterializeCitation> planCitations) = await LinkSignalsAsync(
                planningRepository,
                scopedSignals,
                opportunity,
                planRecord.PlanId,
                cancellationToken).ConfigureAwait(false);

            signalLinksInserted += linked;

            foreach (PlanningMaterializeCitation citation in planCitations)
            {
                if (citations.Count >= 40)
                    break;

                if (citations.All(c => c.SignalId != citation.SignalId))
                    citations.Add(citation);
            }

            IReadOnlyList<PlanningRetrievalCitation> priors = await _retrievalContributor
                .RetrievePriorsForOpportunityAsync(scope, opportunity, cancellationToken)
                .ConfigureAwait(false);

            foreach (PlanningRetrievalCitation prior in priors)
            {
                if (retrievalCitations.Count >= MaxRetrievalCitationsInResponse)
                    break;

                if (retrievalCitations.All(c => c.SignalId != prior.SignalId))
                    retrievalCitations.Add(prior);
            }

            themesInserted++;

            plansInserted++;

            existingKeys.Add(themeKey);
        }

        return new ProductLearningPlanningMaterializeResult
        {
            ThemesInserted = themesInserted,

            PlansInserted = plansInserted,

            SkippedExistingThemeKeys = skippedExisting,

            SignalLinksInserted = signalLinksInserted,

            Citations = citations,

            RetrievalCitations = retrievalCitations,
        };
    }

    /// <summary>Fetches capped recent pilot signals for the scope via <see cref="IProductLearningPilotSignalRepository" />.</summary>
    private static Task<IReadOnlyList<ProductLearningPilotSignalRecord>> HydratePilotSignalsForScopeAsync(
        IProductLearningPilotSignalRepository repository,
        ProductLearningScope scope,
        CancellationToken cancellationToken) =>
        repository.ListRecentForScopeAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            MaxPilotSignalsHydrate,
            cancellationToken);

    private static async Task<(int Inserted, IReadOnlyList<PlanningMaterializeCitation> Citations)> LinkSignalsAsync(
        IProductLearningPlanningRepository repository,
        IReadOnlyList<ProductLearningPilotSignalRecord> scopedSignals,
        ImprovementOpportunity opportunity,
        Guid planId,
        CancellationToken cancellationToken)
    {
        List<ProductLearningPilotSignalRecord> matches =
            MatchSignalsForOpportunity(scopedSignals, opportunity).OrderBy(static s => s.SignalId).ToList();

        int budget = MaxSignalLinksPerPlan;

        int inserted = 0;

        List<PlanningMaterializeCitation> citations = [];

        foreach (ProductLearningPilotSignalRecord row in matches.TakeWhile(_ => budget-- > 0))
        {
            await repository
                .AddPlanSignalLinkAsync(
                    new ProductLearningImprovementPlanSignalLinkRecord
                    {
                        PlanId = planId,
                        SignalId = row.SignalId,
                        TriageStatusSnapshot = null
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            inserted++;

            citations.Add(ToCitation(row));
        }

        return (inserted, citations);
    }

    private static PlanningMaterializeCitation ToCitation(ProductLearningPilotSignalRecord row)
    {
        string? comment = row.CommentShort;

        const int maxSnippetLength = 240;
        if (!string.IsNullOrWhiteSpace(comment) && comment.Length > maxSnippetLength)
        {
            int end = char.IsSurrogatePair(comment, maxSnippetLength - 1) ? maxSnippetLength - 1 : maxSnippetLength;
            comment = comment[..end];
        }

        return new PlanningMaterializeCitation
        {
            SignalId = row.SignalId,
            Subject = row.SubjectType,
            CommentSnippet = comment
        };
    }

    private static IEnumerable<ProductLearningPilotSignalRecord> MatchSignalsForOpportunity(
        IReadOnlyList<ProductLearningPilotSignalRecord> scoped,
        ImprovementOpportunity opportunity)
    {
        string? aggregateKey = opportunity.SourceAggregateKey;

        if (string.IsNullOrWhiteSpace(aggregateKey))

            yield break;


        if (aggregateKey.StartsWith("trend:", StringComparison.Ordinal))
        {
            string trendKey = aggregateKey["trend:".Length..];

            foreach (ProductLearningPilotSignalRecord row in scoped)
            {
                string built = ProductLearningSignalAggregations.BuildTrendKey(row.SubjectType, row.ArtifactHint);

                if (string.Equals(built, trendKey, StringComparison.Ordinal))

                    yield return row;
            }

            yield break;
        }

        foreach (ProductLearningPilotSignalRecord row in scoped)
        {
            string built = ProductLearningSignalAggregations.BuildAggregateKey(
                row.PatternKey,
                row.SubjectType,
                row.ArtifactHint);

            if (string.Equals(built, aggregateKey, StringComparison.Ordinal))

                yield return row;
        }
    }
}
