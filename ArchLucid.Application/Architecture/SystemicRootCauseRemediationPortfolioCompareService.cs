using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRootCauseRemediationPortfolioCompareService
{
    Task<SystemicRootCausePortfolioCompareResponse?> TryCompareAsync(
        string runId,
        SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class SystemicRootCauseRemediationPortfolioCompareService(
    ISystemicRootCauseRemediationAdvisoryService remediationAdvisoryService,
    IReviewedPortfolioWorkbenchSource workbenchSource,
    RemediationPortfolioGraphReader graphReader,
    IRunRepository runRepository,
    IScopeContextProvider scopeContextProvider,
    OperationalDependencyGraphQuery? dependencyGraphQuery,
    TimeProvider clock) : ISystemicRootCauseRemediationPortfolioCompareService
{
    public async Task<SystemicRootCausePortfolioCompareResponse?> TryCompareAsync(
        string runId,
        SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.OptionActionBindings.Count is < 1 or > 12)
        {
            return null;
        }

        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await remediationAdvisoryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (advisory is null)
        {
            return null;
        }

        if (request.ReviewedCaptureAttachment is not null
            && !SystemicRemediationReviewedCaptureAttachmentValidator.TryValidate(
                runId,
                request.ReviewedCaptureAttachment,
                advisory,
                out string? attachmentFailure))
        {
            return Hold(attachmentFailure ?? "reviewed_capture_attachment_invalid");
        }

        if (!Guid.TryParse(runId, out Guid runGuid) || runGuid == Guid.Empty)
        {
            return Hold("invalid_run_id");
        }

        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        RunRecord? run = await runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

        if (run is null)
        {
            return Hold("run_not_found");
        }

        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        ReviewedPortfolioWorkbenchInput? workbench =
            await workbenchSource.ReadAsync(projectScope, cancellationToken).ConfigureAwait(false);

        if (workbench is not { Proposal.Binding.Scope: { } snapshot })
        {
            return Hold("reviewed_portfolio_capture_missing");
        }

        RemediationPortfolioGraph graph;
        try
        {
            graph = await graphReader
                .ReadAsync(snapshot, workbench.Proposal, workbench.ProposalSha256, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Hold("reviewed_portfolio_graph_unavailable");
        }

        PortfolioOptimizationPin pin = workbench.Pin.Graph;
        DateTimeOffset now = clock.GetUtcNow();
        PortfolioPrerequisiteReceipt? receipt = MapReceipt(pin, request.PrerequisiteReceipt);
        List<PortfolioOption> options = BuildOptions(advisory, request.OptionActionBindings);
        VerifiedSharedModulePreference? preference = BuildPreference(advisory);

        PortfolioOptionsComparison? comparison = RemediationPortfolioOptionComparison.Compare(
            pin,
            graph,
            workbench.Request.Planning,
            options,
            receipt,
            now,
            preference,
            cancellationToken);

        if (comparison is null)
        {
            return Hold("portfolio_compare_invalid_input");
        }

        Guid graphSnapshotId = run.GraphSnapshotId ?? Guid.Empty;
        PortfolioSecondOrderEvaluation secondOrder = await EvaluateSecondOrderAsync(
                scope,
                projectScope,
                runGuid,
                graphSnapshotId,
                request,
                preference,
                cancellationToken)
            .ConfigureAwait(false);

        Dictionary<string, SystemicRootCauseRemediationLayerOption> layerByOptionId = advisory.LayerOptions
            .ToDictionary(static row => row.OptionId, static row => row, StringComparer.Ordinal);

        SystemicRootCausePortfolioLayerOptionResourceBindingIndex resourceBindings =
            SystemicRootCausePortfolioLayerOptionResourceBindingIndex.Build(advisory.PortfolioProposalBinding);

        return Map(comparison, preference, secondOrder, layerByOptionId, resourceBindings);
    }

    private async Task<PortfolioSecondOrderEvaluation> EvaluateSecondOrderAsync(
        ScopeContext scope,
        ProjectScopeKey projectScope,
        Guid runId,
        Guid graphSnapshotId,
        SystemicRootCausePortfolioCompareRequest request,
        VerifiedSharedModulePreference? sharedModulePreference,
        CancellationToken cancellationToken)
    {
        if (dependencyGraphQuery is null || graphSnapshotId == Guid.Empty)
        {
            return new PortfolioSecondOrderEvaluation(
                CollectGraphUnavailableGaps(request, sharedModulePreference),
                null,
                null,
                null);
        }

        OperationalDependencyGraph? graph = await dependencyGraphQuery
            .ReadForArchitectureRunAsync(scope, new OperationalArchitectureEvidencePin(runId, graphSnapshotId), cancellationToken)
            .ConfigureAwait(false);

        if (graph is null)
        {
            return new PortfolioSecondOrderEvaluation(
                CollectGraphUnavailableGaps(request, sharedModulePreference),
                null,
                null,
                null);
        }

        ConcentrationGraphPreviewBindingResolver.Resolution concentrationBinding =
            sharedModulePreference is not null
                ? ConcentrationGraphPreviewBindingResolver.ResolveSharedModuleRollout(request)
                : ConcentrationGraphPreviewBindingResolver.Resolve(request);

        ArchitectureRunSecondOrderAssuranceEvaluator.Evaluation evaluation = ArchitectureRunSecondOrderAssuranceEvaluator.Evaluate(
            graph,
            graphSnapshotId,
            projectScope,
            request.FailureDomainNodePairs,
            concentrationBinding.WantsConcentration && concentrationBinding.IncludeRecordedConcentrationPreview,
            concentrationBinding.WantsConcentration ? concentrationBinding.ConcentrationContingencies : [],
            concentrationBinding.WantsConcentration ? concentrationBinding.GraphBinding : null);

        List<string> gaps = evaluation.SecondOrderAdvisoryGaps.ToList();
        gaps.AddRange(concentrationBinding.EvidenceGaps);

        PortfolioConcentrationEvaluationContext? concentrationContext = concentrationBinding.WantsConcentration
            ? new PortfolioConcentrationEvaluationContext(
                concentrationBinding.WantsConcentration,
                concentrationBinding.IncludeRecordedConcentrationPreview,
                concentrationBinding.ConcentrationContingencies,
                concentrationBinding.GraphBinding,
                projectScope,
                graphSnapshotId)
            : null;

        return new PortfolioSecondOrderEvaluation(
            gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            evaluation.ConcentrationGraphPreview,
            graph,
            concentrationContext);
    }

    private static List<string> CollectGraphUnavailableGaps(
        SystemicRootCausePortfolioCompareRequest request,
        VerifiedSharedModulePreference? sharedModulePreference)
    {
        List<string> gaps = [];

        if (request.FailureDomainNodePairs.Count > 0)
        {
            gaps.Add("operational_dependency_graph_unavailable_for_second_order");
        }

        ConcentrationGraphPreviewBindingResolver.Resolution concentrationBinding =
            sharedModulePreference is not null
                ? ConcentrationGraphPreviewBindingResolver.ResolveSharedModuleRollout(request)
                : ConcentrationGraphPreviewBindingResolver.Resolve(request);

        if (concentrationBinding.WantsConcentration)
        {
            gaps.Add("concentration_graph_unavailable");
        }

        gaps.AddRange(concentrationBinding.EvidenceGaps);

        return gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    private static SystemicRootCausePortfolioCompareResponse Hold(string gap) =>
        new()
        {
            AuthorizesExecution = false,
            AdvisoryGaps = [gap],
        };

    private static List<PortfolioOption> BuildOptions(
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        IReadOnlyList<SystemicRootCausePortfolioOptionActionBinding> bindings)
    {
        Dictionary<string, SystemicRootCauseRemediationLayerOption> layerOptions = advisory.LayerOptions
            .ToDictionary(static row => row.OptionId, static row => row, StringComparer.Ordinal);

        List<PortfolioOption> options = [];

        foreach (SystemicRootCausePortfolioOptionActionBinding binding in bindings
                     .OrderBy(static row => row.LayerOptionId, StringComparer.Ordinal))
        {
            if (!layerOptions.TryGetValue(binding.LayerOptionId, out SystemicRootCauseRemediationLayerOption? layer))
            {
                continue;
            }

            RemediationCausalLayer portfolioLayer = MapLayer(layer.Layer);
            options.Add(new PortfolioOption(
                binding.LayerOptionId,
                portfolioLayer,
                binding.PortfolioActionIds.ToList()));
        }

        return options;
    }

    private static VerifiedSharedModulePreference? BuildPreference(
        SystemicRootCauseRemediationAdvisoryResponse advisory)
    {
        string? recommended = advisory.RecommendedOptionId;

        if (string.IsNullOrWhiteSpace(recommended)
            || !recommended.StartsWith("shared-module:", StringComparison.Ordinal))
        {
            return null;
        }

        SystemicRootCauseRemediationLayerOption? option = advisory.LayerOptions
            .FirstOrDefault(row => string.Equals(row.OptionId, recommended, StringComparison.Ordinal));

        if (option is null
            || !string.Equals(option.Layer, RemediationCausalLayerKind.SharedModule, StringComparison.Ordinal)
            || option.RequiresHumanApproval)
        {
            return null;
        }

        return new VerifiedSharedModulePreference(recommended);
    }

    private static RemediationCausalLayer MapLayer(string layer) =>
        layer switch
        {
            RemediationCausalLayerKind.SharedModule => RemediationCausalLayer.SharedModule,
            RemediationCausalLayerKind.Resource => RemediationCausalLayer.Resource,
            RemediationCausalLayerKind.Guardrail => RemediationCausalLayer.Guardrail,
            _ => RemediationCausalLayer.Resource,
        };

    private static PortfolioPrerequisiteReceipt? MapReceipt(
        PortfolioOptimizationPin pin,
        SystemicRootCausePortfolioPrerequisiteReceipt? receipt)
    {
        if (receipt is null || receipt.Checks.Count == 0)
        {
            return null;
        }

        List<RemediationPrerequisiteCheck> checks = [];

        foreach (SystemicRootCausePortfolioPrerequisiteCheck row in receipt.Checks)
        {
            if (!TryParsePrerequisite(row.Requirement, out RemediationPrerequisite requirement))
            {
                continue;
            }

            RemediationPrerequisiteState state = row.State switch
            {
                "Met" => RemediationPrerequisiteState.Met,
                "NotMet" => RemediationPrerequisiteState.NotMet,
                _ => RemediationPrerequisiteState.Unknown,
            };

            if (string.IsNullOrWhiteSpace(row.EvidenceId) && state is not RemediationPrerequisiteState.Unknown)
            {
                continue;
            }

            checks.Add(new RemediationPrerequisiteCheck(
                row.PortfolioActionId,
                requirement,
                state,
                row.EvidenceId ?? string.Empty));
        }

        return new PortfolioPrerequisiteReceipt(pin, receipt.ObservedAt, receipt.ExpiresAt, checks);
    }

    private static SystemicRootCausePortfolioCompareResponse Map(
        PortfolioOptionsComparison comparison,
        VerifiedSharedModulePreference? preference,
        PortfolioSecondOrderEvaluation secondOrder,
        IReadOnlyDictionary<string, SystemicRootCauseRemediationLayerOption> layerByOptionId,
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex resourceBindings)
    {
        IReadOnlyList<string> secondOrderAdvisoryGaps = secondOrder.AdvisoryGaps;
        bool blocksRecommendation = SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(secondOrderAdvisoryGaps);
        List<string> advisoryGaps = [];
        SystemicRootCausePortfolioSecondOrderGapPolicy.AppendAdvisoryGapCodes(secondOrderAdvisoryGaps, advisoryGaps);
        List<SystemicRootCausePortfolioConcentrationContingencyDelta> concentrationDeltas =
            SystemicRootCausePortfolioConcentrationContingencyDeltaBinder.Bind(
                secondOrder.ConcentrationGraphPreview,
                secondOrderAdvisoryGaps);

        SystemicRootCausePortfolioSecondOrderGapPolicy.AppendConcentrationDeltaAdvisoryGap(concentrationDeltas, advisoryGaps);
        SystemicRootCausePortfolioSharedModuleRolloutPolicy.AppendRolloutAdvisoryGaps(
            preference is not null,
            secondOrderAdvisoryGaps,
            advisoryGaps);
        List<string> lowerConcentrationReadyOptionIds =
            SystemicRootCausePortfolioLowerConcentrationAlternatives.SelectReadyOptionIds(
                comparison.Options,
                secondOrderAdvisoryGaps,
                concentrationDeltas);

        List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> perOptionSimulations =
            SystemicRootCausePortfolioPerOptionConcentrationSimulator.Simulate(
                comparison.Options,
                secondOrder.DependencyGraph,
                concentrationDeltas,
                resourceBindings);

        if (perOptionSimulations.Count > 0)
        {
            advisoryGaps.Add("second_order_per_option_contingency_simulated");
        }

        List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> perOptionGraphPreviews =
            SystemicRootCausePortfolioPerOptionConcentrationGraphPreviewRunner.Run(
                comparison.Options,
                secondOrder.DependencyGraph,
                secondOrder.ConcentrationContext,
                resourceBindings);

        if (perOptionGraphPreviews.Count > 0)
        {
            advisoryGaps.Add("second_order_per_option_concentration_preview_rerun");
        }

        return new SystemicRootCausePortfolioCompareResponse
        {
            Options = comparison.Options
                .Select(row => SystemicRootCausePortfolioCompareOptionMapper.Map(row, layerByOptionId, secondOrderAdvisoryGaps))
                .ToList(),
            BestReadyOptionId = blocksRecommendation ? null : comparison.BestReadyOption?.OptionId,
            VerifiedSharedModulePreferenceOptionId = preference?.ModuleOptionId,
            SecondOrderAdvisoryGaps = secondOrderAdvisoryGaps.ToList(),
            SecondOrderBlocksRecommendation = blocksRecommendation,
            LowerConcentrationReadyOptionIds = lowerConcentrationReadyOptionIds,
            SecondOrderConcentrationContingencyDeltas = concentrationDeltas,
            PerOptionConcentrationContingencySimulations = perOptionSimulations,
            PerOptionConcentrationGraphPreviews = perOptionGraphPreviews,
            AdvisoryGaps = advisoryGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            AuthorizesExecution = false,
        };
    }

    private static bool TryParsePrerequisite(string value, out RemediationPrerequisite prerequisite)
    {
        prerequisite = value switch
        {
            nameof(RemediationPrerequisite.Region) => RemediationPrerequisite.Region,
            nameof(RemediationPrerequisite.Sku) => RemediationPrerequisite.Sku,
            nameof(RemediationPrerequisite.Quota) => RemediationPrerequisite.Quota,
            nameof(RemediationPrerequisite.Policy) => RemediationPrerequisite.Policy,
            _ => default,
        };

        return value is nameof(RemediationPrerequisite.Region)
            or nameof(RemediationPrerequisite.Sku)
            or nameof(RemediationPrerequisite.Quota)
            or nameof(RemediationPrerequisite.Policy);
    }
}