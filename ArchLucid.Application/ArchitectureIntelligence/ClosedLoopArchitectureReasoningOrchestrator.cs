using ArchLucid.Application.ArchitectureIntelligence.Stages;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.TechnologyLedger;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed partial class ClosedLoopArchitectureReasoningOrchestrator : IClosedLoopArchitectureReasoningOrchestrator
{
    private readonly IClosedLoopExtractionStage _extractionStage;
    private readonly IClosedLoopInterviewStage _interviewStage;
    private readonly IClosedLoopReviewStage _reviewStage;
    private readonly IClosedLoopRecommendationStage _recommendationStage;
    private readonly IClosedLoopPublishStage _publishStage;
    private readonly IReviewResultCache _reviewResultCache;
    private readonly ClosedLoopContinueRunSingleFlight _continueRunSingleFlight;
    private readonly IArchitectureIntelligenceReviewTierBudgetGuard _tierBudgetGuard;
    private readonly ClosedLoopModelPersistenceHelper _persistenceHelper;
    private readonly GoldenTargetTopologyDraftStage? _goldenTargetDraftStage;

    public ClosedLoopArchitectureReasoningOrchestrator(
        IClosedLoopExtractionStage extractionStage,
        IClosedLoopInterviewStage interviewStage,
        IClosedLoopReviewStage reviewStage,
        IClosedLoopRecommendationStage recommendationStage,
        IClosedLoopPublishStage publishStage,
        IReviewResultCache reviewResultCache,
        IArchitectureIntelligenceReviewTierBudgetGuard tierBudgetGuard,
        ClosedLoopModelPersistenceHelper persistenceHelper,
        ClosedLoopContinueRunSingleFlight? continueRunSingleFlight = null,
        GoldenTargetTopologyDraftStage? goldenTargetDraftStage = null)
    {
        _extractionStage = extractionStage ?? throw new ArgumentNullException(nameof(extractionStage));
        _interviewStage = interviewStage ?? throw new ArgumentNullException(nameof(interviewStage));
        _reviewStage = reviewStage ?? throw new ArgumentNullException(nameof(reviewStage));
        _recommendationStage = recommendationStage ?? throw new ArgumentNullException(nameof(recommendationStage));
        _publishStage = publishStage ?? throw new ArgumentNullException(nameof(publishStage));
        _reviewResultCache = reviewResultCache ?? throw new ArgumentNullException(nameof(reviewResultCache));
        _persistenceHelper = persistenceHelper ?? throw new ArgumentNullException(nameof(persistenceHelper));
        _continueRunSingleFlight = continueRunSingleFlight ?? new ClosedLoopContinueRunSingleFlight();
        _tierBudgetGuard = tierBudgetGuard ?? throw new ArgumentNullException(nameof(tierBudgetGuard));
        _goldenTargetDraftStage = goldenTargetDraftStage;
    }

    public Task<ClosedLoopReasoningResult> RunForNewAuthorityRunAsync(
        ClosedLoopReasoningRequest request,
        ScopeContext scope,
        RunRecord run,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken) =>
        ReviewForNewAuthorityRunAsync(request, new AuthorityClosedLoopModelTarget(scope, run, unitOfWork), cancellationToken);

    public async Task<AuthorityClosedLoopPreparation> PrepareForNewAuthorityRunAsync(
        ClosedLoopReasoningRequest request, ScopeContext scope, RunRecord run,
        IArchLucidUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        AuthorityClosedLoopModelTarget target = new(scope, run, unitOfWork, ReturnPublicationToCaller: true);
        ClosedLoopReasoningResult review = await ReviewForNewAuthorityRunAsync(request, target, cancellationToken);
        return new AuthorityClosedLoopPreparation(review, target.PreparedModel);
    }

    private async Task<ClosedLoopReasoningResult> ReviewForNewAuthorityRunAsync(
        ClosedLoopReasoningRequest request, AuthorityClosedLoopModelTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(target.Scope);
        ArgumentNullException.ThrowIfNull(target.Run);
        ArgumentNullException.ThrowIfNull(target.UnitOfWork);

        ClosedLoopReasoningRequest effectiveRequest = ClosedLoopReasoningRequestSnapshot.Capture(request);
        string tenantId = RequireTenantId(effectiveRequest);
        string runId = ClosedLoopRunIdNormalizer.NormalizeRequired(effectiveRequest.RunId ?? string.Empty);
        if (effectiveRequest.ContinueFromExistingRun || !Guid.TryParse(runId, out Guid requestedRun) || requestedRun != target.Run.RunId ||
            !Guid.TryParse(tenantId, out Guid requestedTenant) || requestedTenant != target.Scope.TenantId)
            throw new ArgumentException("Review must target the supplied new Authority run.", nameof(request));

        cancellationToken.ThrowIfCancellationRequested();
        ArchitectureIntelligenceBudgetDecision budget = await _tierBudgetGuard.EvaluateAsync(effectiveRequest, cancellationToken);
        if (!budget.Permitted)
            return ArchitectureIntelligenceBudgetResultApplier.CreateRejected(runId, budget);

        // Do not share or cache work tied to an open Authority transaction.
        return await ExecuteLiveReviewAsync(
            effectiveRequest, tenantId, runId, budget, null, null, cancellationToken, target);
    }

    public async Task<ClosedLoopReasoningResult> RunAsync(
        ClosedLoopReasoningRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ClosedLoopReasoningRequest effectiveRequest = ClosedLoopReasoningRequestSnapshot.Capture(request);

        string tenantId = RequireTenantId(effectiveRequest);
        string runId = string.IsNullOrWhiteSpace(effectiveRequest.RunId)
            ? Guid.NewGuid().ToString("N")
            : ClosedLoopRunIdNormalizer.NormalizeRequired(effectiveRequest.RunId);

        cancellationToken.ThrowIfCancellationRequested();

        ArchitectureIntelligenceBudgetDecision budget = await _tierBudgetGuard.EvaluateAsync(effectiveRequest, cancellationToken);

        if (!budget.Permitted)
        {
            return ArchitectureIntelligenceBudgetResultApplier.CreateRejected(runId, budget);
        }

        ReviewCacheDependencyManifest? cacheManifest = null;

        if (!effectiveRequest.ContinueFromExistingRun)
        {
            ArchitectureKnowledgeModel? baselineKnowledgeModel = null;
            IReadOnlyList<TechnologyLedgerEntry>? baselineLedgerEntries = null;

            if (!string.IsNullOrWhiteSpace(effectiveRequest.RunId))
            {
                baselineKnowledgeModel = await _persistenceHelper.TryLoadExistingModelAsync(tenantId, runId, cancellationToken);
                baselineLedgerEntries = await _persistenceHelper.TryLoadLedgerEntriesAsync(runId, cancellationToken);
            }

            cacheManifest = ReviewCacheManifestBuilder.Build(
                effectiveRequest,
                baselineKnowledgeModel,
                baselineLedgerEntries);

            using IReviewResultCachePinScope pinScope = !string.IsNullOrWhiteSpace(effectiveRequest.RunId)
                ? _reviewResultCache.PinScope(
                    cacheManifest,
                    ReviewCacheManifestBuilder.BuildWithResolvedRunId(
                        effectiveRequest,
                        runId,
                        baselineKnowledgeModel,
                        baselineLedgerEntries))
                : _reviewResultCache.PinScope(cacheManifest);

            if (!effectiveRequest.PublishToProduct
                && _reviewResultCache.TryGet(cacheManifest, out ClosedLoopReasoningResult? cached)
                && cached is not null)
            {
                return FinalizeCoalescedReviewResult(
                    CreateCoalescedCacheHitResult(
                        cached,
                        cacheManifest),
                    effectiveRequest,
                    runId,
                    budget);
            }

            ClosedLoopReasoningResult shared = await _reviewResultCache.CoalesceAsync(
                cacheManifest,
                ct => CoalesceReviewCacheMissAsync(
                    effectiveRequest,
                    tenantId,
                    runId,
                    budget,
                    cacheManifest,
                    ct),
                cancellationToken,
                effectiveRequest.PublishToProduct);

            return FinalizeCoalescedReviewResult(
                shared,
                effectiveRequest,
                runId,
                budget);
        }

        return await RunContinueFromExistingReviewAsync(
            effectiveRequest,
            tenantId,
            runId,
            budget,
            cancellationToken);
    }
}
