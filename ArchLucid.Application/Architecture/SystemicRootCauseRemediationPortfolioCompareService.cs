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
        List<string> secondOrderGaps = await EvaluateSecondOrderGapsAsync(
                scope,
                runGuid,
                graphSnapshotId,
                request,
                cancellationToken)
            .ConfigureAwait(false);

        if (request.IncludeRecordedConcentrationPreview || request.ConcentrationContingencies.Count > 0)
        {
            secondOrderGaps.AddRange(
                await EvaluateConcentrationGapsAsync(scope, projectScope, runGuid, graphSnapshotId, request, cancellationToken)
                    .ConfigureAwait(false));
        }

        return Map(comparison, preference, secondOrderGaps);
    }

    private async Task<List<string>> EvaluateSecondOrderGapsAsync(
        ScopeContext scope,
        Guid runId,
        Guid graphSnapshotId,
        SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken)
    {
        if (dependencyGraphQuery is null || request.FailureDomainNodePairs.Count == 0 || graphSnapshotId == Guid.Empty)
        {
            return [];
        }

        if (request.FailureDomainNodePairs.Count > 8)
        {
            return ["failure_domain_pair_budget_exceeded"];
        }

        OperationalDependencyGraph? graph = await dependencyGraphQuery
            .ReadForArchitectureRunAsync(scope, new OperationalArchitectureEvidencePin(runId, graphSnapshotId), cancellationToken)
            .ConfigureAwait(false);

        if (graph is null)
        {
            return ["operational_dependency_graph_unavailable_for_second_order"];
        }

        List<string> gaps = [];

        foreach (FailureDomainNodePair pair in request.FailureDomainNodePairs)
        {
            if (string.IsNullOrWhiteSpace(pair.PrimaryNodeId) || string.IsNullOrWhiteSpace(pair.StandbyNodeId))
            {
                gaps.Add("failure_domain_pair_invalid");
                continue;
            }

            FailureDomainIndependenceAdvisoryResponse? advisory =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(
                    graph,
                    pair.PrimaryNodeId.Trim(),
                    pair.StandbyNodeId.Trim());

            if (advisory is null)
            {
                gaps.Add("failure_domain_pair_unavailable");
                continue;
            }

            if (string.Equals(advisory.Verdict, "shared", StringComparison.Ordinal))
            {
                gaps.Add($"shared_failure_domain:{pair.PrimaryNodeId.Trim()}+{pair.StandbyNodeId.Trim()}");
            }
        }

        return gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    private async Task<List<string>> EvaluateConcentrationGapsAsync(
        ScopeContext scope,
        ProjectScopeKey projectScope,
        Guid runId,
        Guid graphSnapshotId,
        SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken)
    {
        if (dependencyGraphQuery is null || graphSnapshotId == Guid.Empty)
        {
            return ["concentration_graph_unavailable"];
        }

        if (request.ConcentrationContingencies.Count > 8)
        {
            return ["concentration_contingency_budget_exceeded"];
        }

        OperationalDependencyGraph? graph = await dependencyGraphQuery
            .ReadForArchitectureRunAsync(scope, new OperationalArchitectureEvidencePin(runId, graphSnapshotId), cancellationToken)
            .ConfigureAwait(false);

        if (graph is null)
        {
            return ["concentration_graph_unavailable"];
        }

        IReadOnlyList<IReadOnlyList<string>>? additional = request.ConcentrationContingencies.Count == 0
            ? null
            : request.ConcentrationContingencies
                .Select(row => (IReadOnlyList<string>)row.UnavailableDependencyIds.Order(StringComparer.Ordinal).ToList())
                .ToList();

        bool includeAuto = request.IncludeRecordedConcentrationPreview;
        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built = includeAuto
            ? OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(graph, additionalContingencies: additional)
            : OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies: 0,
                additionalContingencies: additional);

        if (built is null)
        {
            return ["concentration_scenario_unavailable"];
        }

        List<string> gaps = built.CompletenessGaps
            .Select(row => $"concentration_completeness:{row}")
            .ToList();

        if (built.Request is null)
        {
            return gaps;
        }

        OperationalDependencyConcentrationPreviewResponse? preview =
            OperationalDependencyConcentrationAdvisoryService.TryPreview(projectScope, graphSnapshotId, built.Request);

        if (preview is null)
        {
            gaps.Add("concentration_preview_invalid");
            return gaps;
        }

        foreach (OperationalDependencyConcentrationPreviewCase row in preview.Cases)
        {
            if (row.DefiniteNewCriticalOutages.Count == 0)
            {
                continue;
            }

            string unavailable = string.Join(',', row.UnavailableDependencyIds.Order(StringComparer.Ordinal));
            string outages = string.Join(',', row.DefiniteNewCriticalOutages.Order(StringComparer.Ordinal));
            gaps.Add($"concentration_definite:{unavailable}:{outages}");
        }

        return gaps;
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
        IReadOnlyList<string> secondOrderAdvisoryGaps)
    {
        bool blocksRecommendation = secondOrderAdvisoryGaps.Any(static gap =>
            gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)
            || gap.StartsWith("concentration_definite:", StringComparison.Ordinal));

        List<string> advisoryGaps = [];

        if (secondOrderAdvisoryGaps.Any(static gap => gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_shared_failure_domain");
        }

        if (secondOrderAdvisoryGaps.Any(static gap => gap.StartsWith("concentration_definite:", StringComparison.Ordinal)))
        {
            advisoryGaps.Add("second_order_concentration_risk");
        }

        return new SystemicRootCausePortfolioCompareResponse
        {
            Options = comparison.Options.Select(MapOption).ToList(),
            BestReadyOptionId = blocksRecommendation ? null : comparison.BestReadyOption?.OptionId,
            VerifiedSharedModulePreferenceOptionId = preference?.ModuleOptionId,
            SecondOrderAdvisoryGaps = secondOrderAdvisoryGaps.ToList(),
            SecondOrderBlocksRecommendation = blocksRecommendation,
            AdvisoryGaps = advisoryGaps,
            AuthorizesExecution = false,
        };
    }

    private static SystemicRootCausePortfolioOptionAssessment MapOption(PortfolioOptionAssessment row) =>
        new()
        {
            OptionId = row.OptionId,
            Layer = MapLayerOut(row.Layer),
            Status = MapStatus(row.Status),
            ModeledCoveragePoints = row.Plan?.ModeledCoveragePoints,
            Prerequisites = row.Prerequisites.Select(MapPrerequisite).ToList(),
            Issues = row.Issues.Select(static issue => issue.Reason).Order(StringComparer.Ordinal).ToList(),
        };

    private static SystemicRootCausePortfolioPrerequisiteAssessment MapPrerequisite(
        PortfolioPrerequisiteAssessment row) =>
        new()
        {
            PortfolioActionId = row.ActionId,
            Requirement = row.Requirement.ToString(),
            State = row.State.ToString(),
            EvidenceId = row.EvidenceId,
        };

    private static string MapLayerOut(RemediationCausalLayer layer) =>
        layer switch
        {
            RemediationCausalLayer.SharedModule => RemediationCausalLayerKind.SharedModule,
            RemediationCausalLayer.Guardrail => RemediationCausalLayerKind.Guardrail,
            _ => RemediationCausalLayerKind.Resource,
        };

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

    private static string MapStatus(PortfolioOptionStatus status) =>
        status switch
        {
            PortfolioOptionStatus.ReadyWithinModeledBounds => "readyWithinModeledBounds",
            PortfolioOptionStatus.PrerequisiteFailed => "prerequisiteFailed",
            PortfolioOptionStatus.PrerequisiteUnknown => "prerequisiteUnknown",
            PortfolioOptionStatus.Infeasible => "infeasible",
            _ => "invalidSelection",
        };
}