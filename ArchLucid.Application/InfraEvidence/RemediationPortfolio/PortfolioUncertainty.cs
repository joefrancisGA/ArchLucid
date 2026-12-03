using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>Solver-neutral, advisory-only planning over a separately authorized capture.</summary>
public static class PortfolioUncertainty
{
    public const string Version = "FND121-reviewed-scenarios-v1";

    public enum RolloutKind { Full, Staged, Compensating }
    public enum Verdict { InvalidInput, FeasibleWithinModeledBounds, Infeasible, InsufficientEvidence, SearchInterrupted }

    /// <summary>All stages use UTC and an explicit common observation/planning horizon per rollout.</summary>
    public sealed record Stage(string Id, OperationalPolicyWindow Window, IReadOnlyList<string> ActionIds);

    /// <summary>
    /// Bounds are for every permitted selection touching this service at this stage, not just the full rollout.
    /// Previously scheduled actions may be named to review effects that persist after deployment.
    /// </summary>
    public sealed record ServiceEvidence(string StageId, string ServiceId, IReadOnlyList<string> ReviewedActionIds,
        string BasisId, int? MinimumAvailabilityBasisPoints, OperationalRiskBand? MaximumOperationalRisk,
        int? MinimumAvailableOperators, bool? VerifiedRollbackReadiness);

    /// <summary>An upper-bound outage envelope. All actions in the trigger must be selected. No probability is implied.</summary>
    public sealed record Outage(string ServiceId, OperationalPolicyWindow Envelope, IReadOnlyList<string> AllActionIds,
        PortfolioEstimateKind Kind, string BasisId);

    public sealed record Gap(IReadOnlyList<string> AllActionIds, string RequiredDiscovery);

    /// <summary>
    /// ReviewId attests the modeled service inventory and positively triggered coverage are complete except for declared gaps
    /// and actions without reviewed evidence. An empty envelope list expressly attests no modeled incremental disruption.
    /// </summary>
    public sealed record Scenario(string Id, string ReviewId, IReadOnlyList<ServiceEvidence> Services,
        IReadOnlyList<Outage> Outages, IReadOnlyList<Gap> Gaps);

    /// <summary>RequiredActionIds may include reviewed compensators. They never replace original mandatory actions.</summary>
    public sealed record Rollout(string Id, RolloutKind Kind, IReadOnlyList<Stage> Stages, IReadOnlyList<string> RequiredActionIds,
        IReadOnlyList<Scenario> Scenarios);

    public sealed record Service(string Id, bool? ReviewedCriticality, PinnedOperationalSafetyPolicy Policy);
    public sealed record Capture(IReadOnlyList<Service> Services, IReadOnlyList<Rollout> Rollouts);
    public sealed record Pin(PortfolioOptimizationPin Graph, string CaptureSha256);

    /// <summary>Optional lower aggregate budget is a hypothetical comparison, not a modification of tenant policy.</summary>
    public sealed record Request(PortfolioOptimizationRequest Planning, Capture Capture, int MaxAlternatives, long? TighterDisruptionLimit = null);

    public sealed record StageBound(string StageId, long ServiceSecondsUpperBound, int CriticalOutagesUpperBound);
    public sealed record ScenarioBound(string ScenarioId, string ReviewId, long ServiceSecondsUpperBound,
        int CriticalOutagesUpperBound, IReadOnlyList<StageBound> Stages, IReadOnlyList<string> BasisIds, IReadOnlyList<Outage> AppliedOutageEnvelopes);
    public sealed record Finding(string RolloutId, string? ScenarioId, string? StageId, string? ServiceId,
        IReadOnlyList<string> ActionIds, string Reason, bool EvidenceGap = false);

    public sealed record Alternative(string RolloutId, RolloutKind Kind, PortfolioPareto.Alternative Portfolio,
        IReadOnlyList<ScenarioBound> ScenarioBounds, IReadOnlyList<Finding> BindingPolicyConstraints,
        IReadOnlyList<Finding> Preferences, long WorstCaseServiceSeconds, long DisruptionHeadroomServiceMinutes);

    public sealed record RolloutResult(string RolloutId, RolloutKind Kind, Verdict Verdict, PortfolioPareto.Status SearchStatus,
        bool OutputTruncated, int EvaluatedSearchNodes, IReadOnlyList<Alternative> Alternatives,
        IReadOnlyList<Finding> RequiredDiscovery, IReadOnlyList<Finding> Exclusions);

    public sealed record Sensitivity(long HypotheticalLimit, Verdict Verdict, bool? RecommendationChanged,
        string? RecommendedRolloutId, IReadOnlyList<string> RecommendedActionIds, int EvaluatedSearchNodes);

    /// <summary>SearchComplete refers to admitted selections in this reviewed model, not unknown possibilities.</summary>
    public sealed record Result(string ModelVersion, Verdict Verdict, string? InputSha256, bool SearchComplete,
        IReadOnlyList<RolloutResult> Rollouts, Alternative? Recommended, Sensitivity? TighterBudget,
        IReadOnlyList<string> PolicyPins, IReadOnlyList<PortfolioIssue> Issues)
    {
        public bool AuthorizesExecution => false;
    }

    /// <summary>
    /// Computes a pin for an independently reviewed capture. The host must establish authorization outside this solver
    /// and must not authorize arbitrary request content by calling this helper at request time.
    /// </summary>
    public static Pin? PinReviewedInput(RemediationPortfolioGraph graph, Request request)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(request);
        var graphPin = new PortfolioOptimizationPin(graph.Binding, graph.GraphSha256);
        if (request.Planning?.Pin != graphPin || request.Planning.TopN?.Pin != graphPin)
            return null;
        var (_, digest) = PortfolioUncertaintyInput.Snapshot(graph, request);
        return digest is null ? null : new(graphPin, digest);
    }

    public interface IOptimizer
    {
        Result OptimizeUnderUncertainty(Pin authorizedPin, RemediationPortfolioGraph graph, Request request,
            CancellationToken cancellationToken = default);
    }
}
