using System.Net;
using System.Text;

using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using ImpactNode = ArchLucid.Application.InfraEvidence.OperationalImpact.OperationalDependencyNode;

namespace ArchLucid.Application.OperationalDependencies;

public enum OperationalContinuityChangeKind { IdentityGrant, SharedNetworkDependency }

public sealed record OperationalContinuityChange(OperationalContinuityChangeKind Kind, string DependentId,
    string RelationshipRecordId, string ControlId);

/// <summary>Validated by the product host, never deserialized from an operator's scenario request.</summary>
public sealed record OperationalContinuityContext(OperationalDependencyScope Scope, OperationalDependencySnapshot Source,
    string ServiceId, string Environment, DateTimeOffset FromUtc, DateTimeOffset ToUtc);

public sealed record OperationalContinuityNodeObservation(string NodeId, OperationalAvailability State, string EvidenceId);

public sealed record OperationalContinuityBinding(string RelationshipRecordId, string DependentId, string DependencyId,
    OperationalContinuityChangeKind? ControlKind, string? ControlId, bool ConditionObservedActive);

/// <summary>An independently checked required group. Any qualified alternative can satisfy the group.</summary>
public sealed record OperationalContinuityGroup(string DependentId, string GroupId,
    IReadOnlyList<OperationalContinuityBinding> Alternatives, bool AlternativesAccountedFor, bool FailoverExercised,
    bool CapacityVerified, string EvidenceId);

public sealed record OperationalContinuityObjective(int? MaximumCriticalOutages, int? MaximumRecoverySeconds, string EvidenceId);

/// <summary>
/// Server-owned, independently verified facts for one pinned modeled service. Not an HTTP DTO.
/// Completeness is limited to this exact context and never applies to an unobserved environment.
/// </summary>
public sealed record OperationalContinuityReceipt(OperationalContinuityContext Context, DateTimeOffset ObservedAt,
    DateTimeOffset ExpiresAt, bool CompleteForModeledScope, IReadOnlyList<OperationalContinuityNodeObservation> Nodes,
    IReadOnlyList<OperationalContinuityGroup> Groups, OperationalContinuityObjective? Objective);

public enum OperationalContinuityStatusKind { Unknown, Custom }

/// <summary>
/// A typed status value for results. Preserves existing string values while providing a closed-set kind.
/// </summary>
public readonly record struct OperationalContinuityStatus(OperationalContinuityStatusKind Kind, string? CustomValue)
{
    public static OperationalContinuityStatus Unknown => new(OperationalContinuityStatusKind.Unknown, null);

    public static OperationalContinuityStatus FromString(string? value)
        => string.IsNullOrWhiteSpace(value) || value == "unknown"
            ? Unknown
            : new OperationalContinuityStatus(OperationalContinuityStatusKind.Custom, value);

    public override string ToString()
        => Kind == OperationalContinuityStatusKind.Unknown ? "unknown" : (CustomValue ?? "unknown");

    public static implicit operator OperationalContinuityStatus(string value) => FromString(value);

    public static implicit operator string(OperationalContinuityStatus value) => value.ToString();
}

public enum OperationalContinuityServiceFacetKind { Unknown, Custom }

/// <summary>
/// Typed wrapper for fields like Criticality/Before/After/Change that were previously free-form strings.
/// </summary>
public readonly record struct OperationalContinuityServiceFacet(OperationalContinuityServiceFacetKind Kind, string? CustomValue)
{
    public static OperationalContinuityServiceFacet Unknown => new(OperationalContinuityServiceFacetKind.Unknown, null);

    public static OperationalContinuityServiceFacet FromString(string? value)
        => string.IsNullOrWhiteSpace(value) || value == "unknown"
            ? Unknown
            : new OperationalContinuityServiceFacet(OperationalContinuityServiceFacetKind.Custom, value);

    public override string ToString()
        => Kind == OperationalContinuityServiceFacetKind.Unknown ? "unknown" : (CustomValue ?? "unknown");

    public static implicit operator OperationalContinuityServiceFacet(string value) => FromString(value);

    public static implicit operator string(OperationalContinuityServiceFacet value) => value.ToString();
}

public enum OperationalContinuityObjectiveTextKind { Unknown, Custom }

/// <summary>
/// Typed wrapper for objective display fields (e.g., "CriticalOutageObjective", "RecoveryObjective").
/// </summary>
public readonly record struct OperationalContinuityObjectiveText(OperationalContinuityObjectiveTextKind Kind, string? CustomValue)
{
    public static OperationalContinuityObjectiveText Unknown => new(OperationalContinuityObjectiveTextKind.Unknown, null);

    public static OperationalContinuityObjectiveText FromString(string? value)
        => string.IsNullOrWhiteSpace(value) || value == "unknown"
            ? Unknown
            : new OperationalContinuityObjectiveText(OperationalContinuityObjectiveTextKind.Custom, value);

    public override string ToString()
        => Kind == OperationalContinuityObjectiveTextKind.Unknown ? "unknown" : (CustomValue ?? "unknown");

    public static implicit operator OperationalContinuityObjectiveText(string value) => FromString(value);

    public static implicit operator string(OperationalContinuityObjectiveText value) => value.ToString();
}

public enum OperationalContinuityLimitationKind { Unknown, Custom }

/// <summary>
/// Typed wrapper for limitation codes, previously represented as free-form strings.
/// </summary>
public readonly record struct OperationalContinuityLimitation(OperationalContinuityLimitationKind Kind, string? CustomValue)
{
    public static OperationalContinuityLimitation Unknown => new(OperationalContinuityLimitationKind.Unknown, null);

    public static OperationalContinuityLimitation FromString(string? value)
        => string.IsNullOrWhiteSpace(value) || value == "unknown"
            ? Unknown
            : new OperationalContinuityLimitation(OperationalContinuityLimitationKind.Custom, value);

    public override string ToString()
        => Kind == OperationalContinuityLimitationKind.Unknown ? "unknown" : (CustomValue ?? "unknown");

    public static implicit operator OperationalContinuityLimitation(string value) => FromString(value);

    public static implicit operator string(OperationalContinuityLimitation value) => value.ToString();
}

public sealed record OperationalContinuityServiceResult(string Id, string Label, OperationalContinuityServiceFacet Criticality,
    OperationalContinuityServiceFacet Before, OperationalContinuityServiceFacet After, OperationalContinuityServiceFacet Change,
    string? BaselineEvidenceId);

public sealed record OperationalContinuityScenarioResult(IReadOnlyList<OperationalContinuityChange> Changes,
    IReadOnlyList<OperationalContinuityServiceResult> Services, int MinimumNewCriticalOutages, int MaximumNewCriticalOutages,
    OperationalContinuityObjectiveText CriticalOutageObjective, OperationalContinuityObjectiveText RecoveryObjective);

public sealed record OperationalContinuityResult(OperationalContinuityContext Context, OperationalContinuityStatus Status,
    bool ModeledScopeComplete, IReadOnlyList<OperationalContinuityScenarioResult> Scenarios,
    IReadOnlyList<string> EvidenceIds, IReadOnlyList<OperationalContinuityLimitation> Limitations, string DiagramMermaid,
    string ReportMarkdown, OperationalSafetyPlanningFacts? PlanningFacts = null);

/// <summary>Isolated counterfactuals. Does not acquire evidence, write to the graph or approve a change.</summary>
public static class OperationalContinuitySimulation
{
    private const int MaxGraphNodes = 48;
    private const int MaxGraphEdges = 96;
    private const int MaxScenarioNodes = 128;
    private const int MaxActions = 4;
    private const string Unknown = "unknown";
    private const string UnknownAlternative = "continuity/unknown-alternative";

    public static OperationalContinuityResult? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage,
        IReadOnlyList<OperationalContinuityChange> changes, OperationalContinuityReceipt? receipt, DateTimeOffset now,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!graph.Scope.IsComplete || !OperationalPublicAccessSimulation.CoverageMatches(graph, request, coverage)
            || changes is null || changes.Count is < 1 or > MaxActions
            || changes.Any(c => c is null || !Enum.IsDefined(c.Kind) || !Valid(c.DependentId)
                || !Valid(c.RelationshipRecordId) || !Valid(c.ControlId))
            || changes.Distinct().Count() != changes.Count)
            return null;

        var context = new OperationalContinuityContext(graph.Scope, graph.Snapshot, request.ServiceId, request.Environment,
            request.FromUtc, request.ToUtc);
        if (graph.Nodes.Count > 4096 || graph.Edges.Count > 8192)
            return Unavailable("model-budget-exceeded", "bounded-topology-limit");

        var traced = graph.TraceDependencies(request.ServiceId, ct);
        if (traced is null)
            return null;
        if (traced.Count > MaxGraphEdges)
            return Unavailable("model-budget-exceeded", "bounded-topology-limit");

        var edgeIndex = new Dictionary<(string Dependent, string Record), OperationalDependencyEdge>();
        foreach (var edge in traced.Where(e => e.Evidence.Source == graph.Snapshot))
        {
            if (!edgeIndex.TryAdd((edge.DependentId, edge.Evidence.RecordKey), edge))
                return Unavailable("insufficient-evidence", "ambiguous-native-relationship");
        }

        foreach (var change in changes)
        {
            if (!edgeIndex.TryGetValue((change.DependentId, change.RelationshipRecordId), out var edge)
                || !MatchesKind(change.Kind, edge.Kind))
                return null;
        }

        if (receipt is null || receipt.Context != context || !OperationalDependencyCoverageEvaluator.IsInWindow(graph.Snapshot, request)
            || string.IsNullOrWhiteSpace(graph.Snapshot.SourceVersion)
            || OperationalDependencyCoverageEvaluator.AsUtc(graph.Snapshot.RecordedUtc) is not { } captured
            || receipt.ObservedAt < captured || receipt.ObservedAt > now || receipt.ObservedAt < request.FromUtc
            || receipt.ObservedAt > request.ToUtc || receipt.ExpiresAt <= now || receipt.ExpiresAt <= receipt.ObservedAt
            || receipt.ExpiresAt - receipt.ObservedAt > OperationalRouteEvidenceReader.MaximumObservationAge
            || receipt.Nodes is null || receipt.Groups is null || receipt.Nodes.Count > MaxGraphNodes
            || receipt.Groups.Count > MaxGraphEdges)
            return Unavailable("insufficient-evidence", "fresh-scoped-operational-observations-required");

        var nodeIds = traced.SelectMany(e => new[] { e.DependentId, e.DependencyId }).Append(request.ServiceId)
            .ToHashSet(StringComparer.Ordinal);
        if (nodeIds.Count > MaxGraphNodes)
            return Unavailable("model-budget-exceeded", "bounded-topology-limit");
        var nodes = graph.Nodes.Where(n => nodeIds.Contains(n.Id)).OrderBy(n => n.Id, StringComparer.Ordinal).ToArray();
        if (nodes.Length != nodeIds.Count || nodes.Select(n => n.Id).Distinct(StringComparer.Ordinal).Count() != nodes.Length)
            return Unavailable("insufficient-evidence", "ambiguous-operational-node");

        var observations = new Dictionary<string, OperationalContinuityNodeObservation>(StringComparer.Ordinal);
        foreach (var observation in receipt.Nodes)
        {
            if (observation is null || !Valid(observation.NodeId) || !nodeIds.Contains(observation.NodeId)
                || !Enum.IsDefined(observation.State) || !Valid(observation.EvidenceId)
                || !observations.TryAdd(observation.NodeId, observation))
                return Unavailable("insufficient-evidence", "invalid-or-conflicting-baseline-observation");
        }

        var gates = new Dictionary<(string Dependent, string Record), (string Id, OperationalContinuityBinding Binding)>();
        var effects = nodeIds.ToDictionary(id => id, _ => new List<IReadOnlyList<string>>(), StringComparer.Ordinal);
        List<ImpactNode> gatesForEvaluation = [];
        HashSet<(string, string)> seenGroups = [];
        List<string> evidence = observations.Values.Select(o => o.EvidenceId).ToList();
        List<string> limitations = ["counterfactual-not-observed-outcome", "recovery-time-not-modeled"];
        bool allGroupsQualified = true;
        foreach (var group in receipt.Groups)
        {
            ct.ThrowIfCancellationRequested();
            if (group is null || !Valid(group.DependentId) || !nodeIds.Contains(group.DependentId)
                || !Valid(group.GroupId) || !seenGroups.Add((group.DependentId, group.GroupId))
                || !Valid(group.EvidenceId) || group.Alternatives is not { Count: >= 1 and <= 15 }
                || effects[group.DependentId].Count == 16)
                return Unavailable("insufficient-evidence", "invalid-or-conflicting-dependency-group");

            bool qualifiedFailover = group.Alternatives.Count == 1 || group.FailoverExercised && group.CapacityVerified;
            allGroupsQualified &= group.AlternativesAccountedFor && qualifiedFailover;
            if (!qualifiedFailover && !limitations.Contains("failover-or-capacity-not-verified", StringComparer.Ordinal))
                limitations.Add("failover-or-capacity-not-verified");

            List<string> groupGates = [];
            foreach (var binding in group.Alternatives)
            {
                if (binding is null || !Valid(binding.RelationshipRecordId) || binding.DependentId != group.DependentId
                    || !edgeIndex.TryGetValue((binding.DependentId, binding.RelationshipRecordId), out var edge)
                    || binding.DependencyId != edge.DependencyId || edge.Evidence.Provenance != ProvenanceKind.ObservedFact
                    || edge.Semantics.Requirement == OperationalDependencyRequirement.Conditional && !binding.ConditionObservedActive
                    || (binding.ControlKind is { } kind && (!MatchesKind(kind, edge.Kind) || !Valid(binding.ControlId)))
                    || (binding.ControlKind is null && binding.ControlId is not null))
                    return Unavailable("insufficient-evidence", "unverified-dependency-binding");

                string gateId = $"continuity/gate/{gates.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                if (nodeIds.Contains(gateId) || !gates.TryAdd((binding.DependentId, binding.RelationshipRecordId), (gateId, binding)))
                    return Unavailable("insufficient-evidence", "duplicate-dependency-binding");

                gatesForEvaluation.Add(new ImpactNode(gateId,
                    qualifiedFailover ? OperationalAvailability.Available : OperationalAvailability.Unknown, false,
                    [[binding.DependencyId]]));
                groupGates.Add(gateId);
            }

            if (!group.AlternativesAccountedFor)
                groupGates.Add(UnknownAlternative);

            effects[group.DependentId].Add(groupGates);
            evidence.Add(group.EvidenceId);
        }

        if (nodeIds.Contains(UnknownAlternative) || nodes.Length + gatesForEvaluation.Count + 1 > MaxScenarioNodes)
            return Unavailable("model-budget-exceeded", "bounded-topology-limit");

        var removed = new string[changes.Count];
        var seenGates = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < changes.Count; i++)
        {
            var change = changes[i];
            if (!gates.TryGetValue((change.DependentId, change.RelationshipRecordId), out var gate)
                || gate.Binding.ControlKind != change.Kind || gate.Binding.ControlId != change.ControlId
                || !seenGates.Add(gate.Id))
                return Unavailable("insufficient-evidence", "exact-grant-or-network-control-not-verified");

            removed[i] = gate.Id;
        }

        bool complete = receipt.CompleteForModeledScope && allGroupsQualified && observations.Count == nodes.Length
            && observations.Values.All(o => o.State != OperationalAvailability.Unknown)
            && traced.All(e => e.Evidence.Source == graph.Snapshot && gates.ContainsKey((e.DependentId, e.Evidence.RecordKey)));
        if (!complete)
            limitations.Add("modeled-topology-incomplete");

        var objective = receipt.Objective;
        if (objective is not null && (!Valid(objective.EvidenceId)
            || objective.MaximumCriticalOutages is < 0 || objective.MaximumRecoverySeconds is < 1))
            return Unavailable("insufficient-evidence", "invalid-scoped-service-objective");
        if (objective is not null)
            evidence.Add(objective.EvidenceId);

        // An infrastructure node is not automatically an outage-counting service.
        var services = nodes.Where(n => n.Id == request.ServiceId
            || n.Kind is OperationalDependencyNodeKind.Application or OperationalDependencyNodeKind.BusinessService).ToArray();
        if (services.Any(n => n.Criticality == OperationalDependencyCriticality.Unspecified))
            limitations.Add("some-service-criticality-unverified");

        var scenarioNodes = nodes.Select(n => new ImpactNode(n.Id,
            observations.GetValueOrDefault(n.Id)?.State ?? OperationalAvailability.Unknown, false, effects[n.Id]))
            .Concat(gatesForEvaluation).Append(new ImpactNode(UnknownAlternative, OperationalAvailability.Unknown, false, [])).ToArray();
        var baseline = OperationalImpactEvaluator.Assess(new OperationalScenario(scenarioNodes, [], complete));
        var dependents = scenarioNodes.SelectMany(node => node.Requires.SelectMany(group => group)
            .Select(prerequisite => (prerequisite, node.Id))).ToLookup(pair => pair.prerequisite, pair => pair.Id, StringComparer.Ordinal);
        List<OperationalContinuityScenarioResult> scenarios = [];
        for (int i = 0; i < changes.Count; i++)
            AddScenario([changes[i]], [removed[i]]);
        if (changes.Count > 1)
            AddScenario(changes.ToArray(), removed);

        var result = new OperationalContinuityResult(context, "modeled", complete, scenarios.AsReadOnly(),
            evidence.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
            limitations.ConvertAll(OperationalContinuityLimitation.FromString).AsReadOnly(), "", "");
        return Present(result);

        OperationalContinuityResult Unavailable(string status, string reason) =>
            Present(new OperationalContinuityResult(context, status, false, [], [], [reason], "", ""));

        void AddScenario(IReadOnlyList<OperationalContinuityChange> selected, IReadOnlyList<string> targets)
        {
            ct.ThrowIfCancellationRequested();
            var after = OperationalImpactEvaluator.Assess(new OperationalScenario(scenarioNodes, targets, complete));
            var downstream = DownstreamFrom(targets, dependents, ct);
            var rows = new List<OperationalContinuityServiceResult>(services.Length);
            int minimum = 0, maximum = 0;
            foreach (var service in services)
            {
                var beforeValue = baseline.Services[service.Id];
                var afterValue = after.Services[service.Id];
                bool affected = downstream.Contains(service.Id);
                string change = !affected ? "not-in-recorded-change-path" : (beforeValue, afterValue) switch
                {
                    (OperationalAvailability.Available, OperationalAvailability.Unavailable) => "new-modeled-outage",
                    (OperationalAvailability.Available, OperationalAvailability.Available) => "available-in-modeled-scope",
                    (OperationalAvailability.Unavailable, OperationalAvailability.Unavailable) => "already-unavailable-in-model",
                    _ => Unknown,
                };
                if (affected && service.Criticality == OperationalDependencyCriticality.Critical)
                {
                    if (change == "new-modeled-outage")
                        minimum++;
                    if (beforeValue != OperationalAvailability.Unavailable && afterValue != OperationalAvailability.Available)
                        maximum++;
                }

                rows.Add(new OperationalContinuityServiceResult(service.Id, service.Label, service.Criticality.ToString(),
                    beforeValue.ToString().ToLowerInvariant(), afterValue.ToString().ToLowerInvariant(), change,
                    observations.GetValueOrDefault(service.Id)?.EvidenceId));
            }

            string objectiveResult = objective?.MaximumCriticalOutages is not int allowed ? "not-pinned" :
                minimum > allowed ? "modeled-outage-limit-exceeded" :
                !complete || maximum > allowed || services.Any(s => s.Criticality == OperationalDependencyCriticality.Unspecified)
                    ? Unknown : "within-modeled-outage-limit";
            scenarios.Add(new OperationalContinuityScenarioResult(selected, rows.AsReadOnly(), minimum, maximum,
                objectiveResult, objective?.MaximumRecoverySeconds is null ? "not-pinned" : "recovery-time-unverified"));
        }
    }

    private static HashSet<string> DownstreamFrom(IReadOnlyList<string> targets, ILookup<string, string> dependents,
        CancellationToken ct)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(targets);
        while (pending.TryPop(out string? id))
        {
            ct.ThrowIfCancellationRequested();
            if (visited.Add(id))
                foreach (string dependent in dependents[id])
                    pending.Push(dependent);
        }

        return visited;
    }

    private static bool MatchesKind(OperationalContinuityChangeKind kind, OperationalDependencyKind relationship) => kind switch
    {
        OperationalContinuityChangeKind.IdentityGrant => relationship == OperationalDependencyKind.Identity,
        OperationalContinuityChangeKind.SharedNetworkDependency => relationship is OperationalDependencyKind.NetworkAttachment
            or OperationalDependencyKind.DnsConfiguration,
        _ => false,
    };

    private static bool Valid(string? value) =>
        value is { Length: > 0 and <= 512 } && !char.IsWhiteSpace(value[0]) && !char.IsWhiteSpace(value[^1])
        && !value.Any(char.IsControl);

    private static OperationalContinuityResult Present(OperationalContinuityResult result)
    {
        StringBuilder diagram = new("flowchart TD\n");
        StringBuilder report = new("# Operational continuity preview\n\n");
        report.AppendLine("Counterfactual model only. No changes to customer resources and no observed outage or approval.");
        report.AppendLine($"Source: {result.Context.Source.SnapshotId:D} / {Safe(result.Context.Source.SourceVersion ?? "not recorded")}");
        report.AppendLine($"Environment: {Safe(result.Context.Environment)}");
        report.AppendLine($"Observation window: {result.Context.FromUtc:O} to {result.Context.ToUtc:O}");
        report.AppendLine($"Status: {result.Status}. Modeled scope complete: {result.ModeledScopeComplete}.");
        int id = 0;
        foreach (var scenario in result.Scenarios)
        {
            string name = string.Join(" + ", scenario.Changes.Select(c => c.Kind));
            int root = id++;
            diagram.AppendLine($"    fnd119_n{root}[\"{name}\"]");
            report.AppendLine($"\n## {name}");
            foreach (var change in scenario.Changes)
                report.AppendLine($"- Control {Safe(change.ControlId)} / evidence {Safe(change.RelationshipRecordId)}");
            report.AppendLine($"- New critical outages among modeled services: {scenario.MinimumNewCriticalOutages}–{scenario.MaximumNewCriticalOutages}.");
            report.AppendLine($"- Outage objective: {scenario.CriticalOutageObjective}. Recovery objective: {scenario.RecoveryObjective}.");
            foreach (var row in scenario.Services)
            {
                string label = new(row.Label.Take(72).Select(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' ? c : ' ').ToArray());
                diagram.AppendLine($"    fnd119_n{root} --> fnd119_n{id++}[\"{label}: {row.Change}\"]");
                report.AppendLine($"- {Safe(row.Label)}: {row.Before} → {row.After} ({row.Change}). Evidence: {Safe(row.BaselineEvidenceId ?? "not established")}.");
            }
        }

        foreach (var evidence in result.EvidenceIds)
            report.AppendLine($"- Evidence: {Safe(evidence)}");
        foreach (var limit in result.Limitations)
            report.AppendLine($"- Limitation: {limit}");

        return result with { DiagramMermaid = diagram.ToString(), ReportMarkdown = report.ToString() };

        static string Safe(string value) => string.Concat(WebUtility.HtmlEncode(value)
            .Select(c => char.IsControl(c) ? " " : c is '[' or ']' or '(' or ')' or '*' or '_' or '`' or '\\' ? "\\" + c : c.ToString()));
    }
}
