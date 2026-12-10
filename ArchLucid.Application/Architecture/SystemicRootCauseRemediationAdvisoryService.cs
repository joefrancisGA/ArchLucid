using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRootCauseRemediationAdvisoryService
{
    Task<SystemicRootCauseRemediationAdvisoryResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default);
}

public sealed class SystemicRootCauseRemediationAdvisoryService(
    ISystemicRootCauseCandidateQueryService candidateQueryService,
    ISystemicRootCauseRemediationPortfolioBindingSource portfolioBindingSource,
    IRunRepository runRepository,
    IOperationalSecurityFindingRepository operationalSecurityFindingRepository,
    IRemediationPatternMatchRepository remediationPatternMatchRepository,
    IScopeContextProvider scopeContextProvider,
    ISystemicRemediationReviewedCaptureSpoolSource reviewedCaptureSpoolSource) : ISystemicRootCauseRemediationAdvisoryService
{
    private readonly ISystemicRootCauseCandidateQueryService _candidateQueryService =
        candidateQueryService ?? throw new ArgumentNullException(nameof(candidateQueryService));

    private readonly ISystemicRootCauseRemediationPortfolioBindingSource _portfolioBindingSource =
        portfolioBindingSource ?? throw new ArgumentNullException(nameof(portfolioBindingSource));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IOperationalSecurityFindingRepository _operationalSecurityFindingRepository =
        operationalSecurityFindingRepository ?? throw new ArgumentNullException(nameof(operationalSecurityFindingRepository));

    private readonly IRemediationPatternMatchRepository _remediationPatternMatchRepository =
        remediationPatternMatchRepository ?? throw new ArgumentNullException(nameof(remediationPatternMatchRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ISystemicRemediationReviewedCaptureSpoolSource _reviewedCaptureSpoolSource =
        reviewedCaptureSpoolSource ?? throw new ArgumentNullException(nameof(reviewedCaptureSpoolSource));

    public async Task<SystemicRootCauseRemediationAdvisoryResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        SystemicRootCauseCandidateResponse? candidates =
            await _candidateQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (candidates is null || candidates.Candidates.Count == 0)
        {
            return null;
        }

        SystemicBenefitDedupSummary dedup = SystemicRootCauseBenefitDedupCalculator.Compute(candidates.Candidates);
        List<SystemicRootCauseRemediationLayerOption> options = BuildLayerOptions(candidates.Candidates, dedup);

        SystemicRootCauseRemediationAdvisoryResponse response = new()
        {
            ContextSnapshotId = candidates.ContextSnapshotId,
            BenefitDedup = dedup,
            LayerOptions = options,
            RecommendedOptionId = SelectRecommendedOption(options),
            AuthorizesExecution = false,
        };

        (RemediationPortfolioProposal Proposal, string ReviewedProposalSha256)? reviewedPortfolioBinding =
            await _portfolioBindingSource.TryGetReviewedProposalForRunAsync(runId, cancellationToken).ConfigureAwait(false);

        if (reviewedPortfolioBinding is { } binding)
        {
            SystemicRootCauseRemediationPortfolioBinder.Apply(response, binding.Proposal, binding.ReviewedProposalSha256);
        }

        (response.PortfolioProposalBinding, response.SuggestedPortfolioCompareBindings) =
            await TryBuildPortfolioBindingAsync(runId, candidates, response, cancellationToken).ConfigureAwait(false);

        response.ReviewedCaptureAttachment = SystemicRemediationReviewedCaptureAttachmentBuilder.Build(runId, response);

        if (Guid.TryParse(runId, out Guid runGuid) && runGuid != Guid.Empty)
        {
            ScopeContext scope = _scopeContextProvider.GetCurrentScope();
            RunRecord? run = await _runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

            if (run is not null)
            {
                ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
                SystemicRemediationReviewedCaptureAttachment? spooled =
                    await _reviewedCaptureSpoolSource.TryReadForRunAsync(projectScope, runId, cancellationToken)
                        .ConfigureAwait(false);

                if (spooled is not null
                    && SystemicRemediationReviewedCaptureAttachmentValidator.TryValidate(runId, spooled, response, out _))
                {
                    response.ReviewedCaptureAttachment = spooled;
                    response.ReviewedCaptureAttachmentFromSpool = true;
                }
            }
        }

        if (response.PortfolioProposalBinding is not null)
        {
            response.PortfolioProposalBinding.ReviewedCaptureAttachment = response.ReviewedCaptureAttachment;
        }

        return response;
    }

    private async Task<(SystemicRootCausePortfolioProposalBinding? Binding, List<SystemicRootCausePortfolioOptionActionBinding> Suggested)> TryBuildPortfolioBindingAsync(
        string runId,
        SystemicRootCauseCandidateResponse candidates,
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(runId, out Guid runGuid) || runGuid == Guid.Empty)
        {
            SystemicRootCausePortfolioProposalBinding orphanBinding =
                SystemicRootCausePortfolioProposalBinder.Bind(candidates, null, new Dictionary<string, Guid>());

            return (orphanBinding, []);
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunRecord? run = await _runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);
        ProjectScopeKey? projectScope = run is null ? null : ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        IEnumerable<string> architectureFindingIds = candidates.Candidates.SelectMany(static c => c.CorrelatedFindingIds);
        IReadOnlyDictionary<string, Guid> operationalMap = projectScope is null
            ? new Dictionary<string, Guid>()
            : await SystemicRootCausePortfolioProposalBinder.ResolveArchitectureFindingOperationalMapAsync(
                    projectScope,
                    architectureFindingIds.ToList(),
                    _operationalSecurityFindingRepository,
                    cancellationToken)
                .ConfigureAwait(false);

        SystemicRootCausePortfolioProposalBinding binding =
            SystemicRootCausePortfolioProposalBinder.Bind(candidates, projectScope, operationalMap);

        await SystemicRootCausePortfolioActionIdResolver.EnrichAsync(
                binding,
                projectScope!,
                _operationalSecurityFindingRepository,
                _remediationPatternMatchRepository,
                cancellationToken)
            .ConfigureAwait(false);

        List<SystemicRootCausePortfolioOptionActionBinding> suggested =
            SystemicRootCausePortfolioActionIdResolver.BuildSuggestedCompareBindings(binding, advisory);

        return (binding, suggested);
    }

    private static List<SystemicRootCauseRemediationLayerOption> BuildLayerOptions(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        SystemicBenefitDedupSummary dedup)
    {
        List<SystemicRootCauseRemediationLayerOption> options = [];

        foreach (SystemicRootCauseCandidate candidate in candidates.OrderBy(static c => c.CandidateId, StringComparer.Ordinal))
        {
            bool requiresHumanApproval = !string.Equals(
                candidate.AttributionStatus,
                SystemicRootCauseAttributionStatus.Confirmed,
                StringComparison.Ordinal);

            List<string> gaps = [];

            if (requiresHumanApproval)
            {
                gaps.Add("systemic_cause_not_confirmed");
            }

            if (candidate.AttributionGaps.Count > 0)
            {
                gaps.Add("provenance_or_correlation_gaps");
            }

            options.Add(new SystemicRootCauseRemediationLayerOption
            {
                OptionId = $"shared-module:{candidate.CandidateId}",
                Layer = RemediationCausalLayerKind.SharedModule,
                CandidateId = candidate.CandidateId,
                SharedModuleReferenceId = candidate.SharedModuleReferenceId,
                AffectedFindingIds = candidate.CorrelatedFindingIds.ToList(),
                ModeledCoveragePoints = dedup.DedupedModeledCoveragePoints,
                RequiresHumanApproval = requiresHumanApproval,
                AdvisoryGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            });

            foreach (string findingId in candidate.CorrelatedFindingIds.Order(StringComparer.Ordinal))
            {
                options.Add(new SystemicRootCauseRemediationLayerOption
                {
                    OptionId = $"resource:{candidate.CandidateId}:{findingId}",
                    Layer = RemediationCausalLayerKind.Resource,
                    CandidateId = candidate.CandidateId,
                    SharedModuleReferenceId = candidate.SharedModuleReferenceId,
                    AffectedFindingIds = [findingId],
                    ModeledCoveragePoints = SystemicRootCauseBenefitDedupCalculator.ScoreFindings([findingId]),
                    RequiresHumanApproval = false,
                    AdvisoryGaps = ["resource_layer_does_not_repair_shared_module_by_default"],
                });
            }
        }

        if (dedup.DedupedCutPointCount > 0)
        {
            options.Add(new SystemicRootCauseRemediationLayerOption
            {
                OptionId = "guardrail:cut-point-commonality",
                Layer = RemediationCausalLayerKind.Guardrail,
                AffectedFindingIds = [],
                ModeledCoveragePoints = dedup.DedupedCutPointCount * 3,
                RequiresHumanApproval = true,
                AdvisoryGaps = ["guardrail_scope_requires_explicit_policy_binding"],
            });
        }

        return options;
    }

    private static string? SelectRecommendedOption(IReadOnlyList<SystemicRootCauseRemediationLayerOption> options)
    {
        SystemicRootCauseRemediationLayerOption? sharedModule = options
            .Where(row => string.Equals(row.Layer, RemediationCausalLayerKind.SharedModule, StringComparison.Ordinal))
            .Where(row => !row.RequiresHumanApproval)
            .OrderByDescending(row => row.ModeledCoveragePoints)
            .ThenBy(row => row.OptionId, StringComparer.Ordinal)
            .FirstOrDefault();

        if (sharedModule is not null)
        {
            return sharedModule.OptionId;
        }

        SystemicRootCauseRemediationLayerOption? resource = options
            .Where(row => string.Equals(row.Layer, RemediationCausalLayerKind.Resource, StringComparison.Ordinal))
            .OrderByDescending(row => row.ModeledCoveragePoints)
            .ThenBy(row => row.OptionId, StringComparer.Ordinal)
            .FirstOrDefault();

        return resource?.OptionId;
    }
}