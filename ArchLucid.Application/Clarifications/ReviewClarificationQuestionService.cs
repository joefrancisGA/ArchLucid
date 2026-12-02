using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Clarifications;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Clarifications;

public sealed class ReviewClarificationQuestionService(
    IAuthorityQueryService authorityQueryService,
    ReviewClarificationQuestionDeriver questionDeriver,
    ReviewClarificationDeltaComputer deltaComputer,
    IArchitectureRequestRepository architectureRequestRepository,
    IArchitectureKnowledgeModelAccess? knowledgeModelAccess = null) : IReviewClarificationQuestionService
{
    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly ReviewClarificationQuestionDeriver _questionDeriver =
        questionDeriver ?? throw new ArgumentNullException(nameof(questionDeriver));

    private readonly ReviewClarificationDeltaComputer _deltaComputer =
        deltaComputer ?? throw new ArgumentNullException(nameof(deltaComputer));

    private readonly IArchitectureRequestRepository _architectureRequestRepository =
        architectureRequestRepository ?? throw new ArgumentNullException(nameof(architectureRequestRepository));

    private readonly IArchitectureKnowledgeModelAccess? _knowledgeModelAccess = knowledgeModelAccess;

    public async Task<ReviewClarificationQuestionsResponse> GetQuestionsAsync(
        ScopeContext scope,
        Guid runId,
        Guid? priorRunId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        RunDetailDto? detail = await _authorityQueryService.GetRunDetailAsync(scope, runId, cancellationToken);

        if (detail is null)
            throw new RunNotFoundException(runId.ToString("N"));

        FindingsSnapshot? findingsSnapshot = detail.FindingsSnapshot;
        IReadOnlyList<Finding> findings = findingsSnapshot?.Findings ?? [];
        IReadOnlyList<ReviewClarificationQuestion> derived = _questionDeriver.DeriveAll(findings);
        IReadOnlyList<ReviewClarificationQuestion> modelQuestions = await DeriveKnowledgeModelQuestionsAsync(
            scope,
            runId,
            cancellationToken);
        List<ReviewClarificationQuestion> allCurrentQuestions = MergeInterviewQuestions(modelQuestions, derived);
        List<ReviewClarificationQuestion> surfacedQuestions = allCurrentQuestions
            .Take(ReviewClarificationQuestionDeriver.MaxSurfacedQuestions)
            .ToList();
        ReviewClarificationDelta? delta = IsCompleteForComparison(findingsSnapshot)
            ? await TryComputeDeltaAsync(scope, runId, detail, priorRunId, allCurrentQuestions, cancellationToken)
            : null;

        return new ReviewClarificationQuestionsResponse
        {
            RunId = runId.ToString("N"),
            Questions = surfacedQuestions,
            TotalDerivedCount = modelQuestions.Count + derived.Count,
            ClarificationRoundAvailable = surfacedQuestions.Count > 0,
            DeltaFromPriorRun = delta,
        };
    }

    private async Task<ReviewClarificationDelta?> TryComputeDeltaAsync(
        ScopeContext scope,
        Guid runId,
        RunDetailDto detail,
        Guid? explicitPriorRunId,
        IReadOnlyList<ReviewClarificationQuestion> currentQuestions,
        CancellationToken cancellationToken)
    {
        // The current run is already scoped. Read only its linked persisted request.
        ArchitectureRequest? request = null;
        if ((explicitPriorRunId is null || detail.GoldenManifest is null)
            && detail.Run.ArchitectureRequestId is { Length: > 0 } requestId)
        {
            request = await _architectureRequestRepository.GetByIdAsync(requestId, cancellationToken);
        }

        Guid? priorRunId = explicitPriorRunId ?? ArchitectureReviewSourceRunResolver.TryParseRunGuid(request?.PriorRunId);
        if (priorRunId is not Guid priorId || priorId == Guid.Empty || priorId == runId)
            return null;

        // Never classify a resolved question as evidence if its assertion source is unavailable.
        IReadOnlyList<string>? assumptions = detail.GoldenManifest?.Assumptions ?? request?.Assumptions;
        if (assumptions is null)
            return null;

        RunDetailDto? priorDetail = await _authorityQueryService.GetRunDetailAsync(scope, priorId, cancellationToken);
        if (priorDetail is null || !IsCompleteForComparison(priorDetail.FindingsSnapshot))
            return null;

        IReadOnlyList<ReviewClarificationQuestion> priorModelQuestions =
            await DeriveKnowledgeModelQuestionsAsync(scope, priorId, cancellationToken);
        List<ReviewClarificationQuestion> priorQuestions = MergeInterviewQuestions(
                priorModelQuestions,
                _questionDeriver.DeriveAll(priorDetail.FindingsSnapshot?.Findings ?? []))
            .Take(ReviewClarificationQuestionDeriver.MaxSurfacedQuestions)
            .ToList();
        if (priorQuestions.Count == 0)
            return null;

        // Compare the prior surfaced round with all current question IDs, not just the display cap.
        return _deltaComputer.Compute(
            priorId.ToString("N"),
            priorQuestions,
            currentQuestions,
            OperatorAssertedClarificationAnswerParser.ExtractQuestionIds(assumptions));
    }

    private static bool IsCompleteForComparison(FindingsSnapshot? snapshot) =>
        snapshot is { GenerationStatus: FindingsSnapshotGenerationStatus.Complete, CoverageOutputUnavailable: false }
        && snapshot.EngineFailures.Count == 0;

    private async Task<IReadOnlyList<ReviewClarificationQuestion>> DeriveKnowledgeModelQuestionsAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken)
    {
        if (_knowledgeModelAccess is null)
            return [];

        ArchitectureKnowledgeModel? model = await _knowledgeModelAccess
            .GetForRunAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        return KnowledgeModelInterviewQuestionDeriver.Derive(model);
    }

    private static List<ReviewClarificationQuestion> MergeInterviewQuestions(
        IReadOnlyList<ReviewClarificationQuestion> modelQuestions,
        IReadOnlyList<ReviewClarificationQuestion> findingsQuestions)
    {
        Dictionary<string, ReviewClarificationQuestion> merged = new(StringComparer.Ordinal);

        foreach (ReviewClarificationQuestion question in modelQuestions)
        {
            if (string.IsNullOrWhiteSpace(question.QuestionId))
                continue;

            merged[question.QuestionId] = question;
        }

        foreach (ReviewClarificationQuestion question in findingsQuestions)
        {
            if (string.IsNullOrWhiteSpace(question.QuestionId))
                continue;

            if (!merged.ContainsKey(question.QuestionId))
                merged[question.QuestionId] = question;
        }

        return merged.Values
            .OrderByDescending(static question => question.Severity)
            .ThenBy(static question => question.QuestionId, StringComparer.Ordinal)
            .ToList();
    }
}
