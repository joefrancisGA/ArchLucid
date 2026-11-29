using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

/// <summary>
///     Projects specialist / closed-loop review findings into authority <see cref="Finding" /> rows
///     for merge into <see cref="FindingsSnapshot" />.
/// </summary>
public interface IArchitectureIntelligenceAuthorityFindingsContributor
{
    Task<IReadOnlyList<Finding>> ContributeAsync(
        ScopeContext scope,
        RunRecord run,
        CancellationToken cancellationToken = default);
}

public sealed class ArchitectureIntelligenceAuthorityFindingsContributor(
    IArchitectureKnowledgeModelAccess? knowledgeModelAccess,
    IAsyncSpecialistReviewService specialistReviewService,
    ISpecialistFindingsSubstantiationService specialistFindingsSubstantiationService) : IArchitectureIntelligenceAuthorityFindingsContributor
{
    private readonly IArchitectureKnowledgeModelAccess? _knowledgeModelAccess = knowledgeModelAccess;

    private readonly IAsyncSpecialistReviewService _specialistReviewService =
        specialistReviewService ?? throw new ArgumentNullException(nameof(specialistReviewService));

    private readonly ISpecialistFindingsSubstantiationService _specialistFindingsSubstantiationService =
        specialistFindingsSubstantiationService
        ?? throw new ArgumentNullException(nameof(specialistFindingsSubstantiationService));

    public async Task<IReadOnlyList<Finding>> ContributeAsync(
        ScopeContext scope,
        RunRecord run,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(run);

        if (_knowledgeModelAccess is null)
            return [];

        ArchitectureKnowledgeModel? model = await _knowledgeModelAccess
            .GetForLoadedRunAsync(scope, run, cancellationToken)
            .ConfigureAwait(false);

        if (model is null)
            return [];

        SpecialistReviewResult review = await _specialistReviewService
            .ReviewAsync(model, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        List<SpecialistReviewFinding> specialistFindings = review.Findings;

        if (specialistFindings.Count == 0)
            return [];

        SpecialistFindingsSubstantiationResult substantiation = await _specialistFindingsSubstantiationService
            .SubstantiateAsync(specialistFindings, cancellationToken)
            .ConfigureAwait(false);

        List<Finding> findings = SpecialistFindingAuthorityEmbedding.Embed(
            ArchitectureIntelligenceProductBridge.ToFindings(substantiation.SubstantiatedFindings));
        findings.AddRange(
            SpecialistFindingAuthorityEmbedding.Embed(
                ArchitectureIntelligenceProductBridge.ToHypothesisLaneFindings(substantiation.Challenges)));

        return findings;
    }
}
