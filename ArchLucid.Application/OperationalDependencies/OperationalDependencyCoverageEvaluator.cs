using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

internal enum OperationalDependencyCheckOutcome { Unavailable, Present, Absent }

/// <summary>Reserved for an independently authorized, persisted collector or probe. Never built from HTTP inputs.</summary>
internal sealed record OperationalDependencyCoverageCheck(
    OperationalDependencyScope Scope, OperationalDependencySnapshot Source, string ServiceId, string Environment,
    OperationalDependencyKind Kind, DateTimeOffset FromUtc, DateTimeOffset ToUtc, bool CapabilityCoversScope,
    bool PermissionsVerified, OperationalDependencyCheckOutcome Outcome, string EvidenceRecordId);

/// <summary>One projection for the dependency coverage JSON, diagram, and downloadable report.</summary>
public static class OperationalDependencyCoverageEvaluator
{
    private const int MaximumTargets = 500;
    private const int MaximumRelationships = 500;
    // Relationship edge statuses (distinct from OperationalDependencyClassCoverageStatuses).
    private const string Unknown = "unknown";
    private const string Verified = "verified";
    private const string Inferred = "inferred";
    private const string Stale = "stale";

    public static OperationalDependencyCoverageResponse? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest? request, CancellationToken cancellationToken = default) =>
        Evaluate(graph, request, [], cancellationToken);

    internal static OperationalDependencyCoverageResponse? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest? request, IReadOnlyList<OperationalDependencyCoverageCheck> checks,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(graph);
        cancellationToken.ThrowIfCancellationRequested();
        OperationalDependencyCoverageTarget[] targets = graph.Nodes
            .OrderBy(node => node.Kind == OperationalDependencyNodeKind.BusinessService ? 0
                : node.Kind == OperationalDependencyNodeKind.Application ? 1 : 2)
            .ThenBy(node => node.Label, StringComparer.Ordinal).ThenBy(node => node.Id, StringComparer.Ordinal)
            .Take(MaximumTargets).Select(node => new OperationalDependencyCoverageTarget(node.Id, node.Label, node.Kind.ToString())).ToArray();
        bool targetsTruncated = graph.Nodes.Count > MaximumTargets;
        if (request is null)
            return new OperationalDependencyCoverageResponse(targets, targetsTruncated, null);

        OperationalDependencyNode? root = graph.Nodes.FirstOrDefault(node => node.Id == request.ServiceId);
        if (root is null)
            return null;

        var labels = graph.Nodes.ToDictionary(node => node.Id, node => node.Label, StringComparer.Ordinal);
        // An edge from a stale or conditional prerequisite may still be investigated, but this is not a
        // claim that upstream edges coexist or that an outage propagates along the trace.
        var trace = graph.TraceDependencies(root.Id, cancellationToken) ?? [];
        var candidates = trace.Where(edge => request.Kinds.Contains(edge.Kind)).ToLookup(edge => edge.Kind);
        var classes = new List<OperationalDependencyClassCoverage>(request.Kinds.Count);
        List<OperationalDependencyCoverageEdge> visibleRelationships = [];
        bool truncated = false;
        foreach (OperationalDependencyKind kind in request.Kinds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OperationalDependencyCoverageCheck[] qualified = checks.Where(check => IsQualified(check, graph, request, kind)).ToArray();
            bool negative = qualified.Any(check => check.Outcome == OperationalDependencyCheckOutcome.Absent);
            bool presentCheck = qualified.Any(check => check.Outcome == OperationalDependencyCheckOutcome.Present);
            bool hasFreshEvidence = candidates[kind].Any(edge => IsInWindow(edge.Evidence.Source, request)
                && edge.Evidence.Provenance is not null);
            bool conflict = negative && (presentCheck || candidates[kind].Any(edge => IsInWindow(edge.Evidence.Source, request)));
            bool scopedAbsence = negative && !conflict;
            List<string> reasons = ClassReasons(graph, request, kind, candidates[kind].Any(), hasFreshEvidence, qualified.Length, conflict);
            classes.Add(new OperationalDependencyClassCoverage(kind.ToString(), conflict
                    ? OperationalDependencyClassCoverageStatuses.Conflicting
                    : scopedAbsence
                        ? OperationalDependencyClassCoverageStatuses.NoDependencyObserved
                        : presentCheck
                            ? OperationalDependencyClassCoverageStatuses.ObservedWithinScope
                            : hasFreshEvidence
                                ? OperationalDependencyClassCoverageStatuses.Partial
                                : OperationalDependencyClassCoverageStatuses.Unknown,
                scopedAbsence, reasons.AsReadOnly(), VerificationFor(kind),
                qualified.Select(check => new OperationalDependencyCoverageCitation(check.Source.SnapshotId,
                    check.EvidenceRecordId, "bounded-source-check", check.Outcome.ToString(), null)).ToArray()));

            foreach (OperationalDependencyEdge edge in candidates[kind])
            {
                if (visibleRelationships.Count == MaximumRelationships)
                {
                    truncated = true;
                    break;
                }

                (string status, string reason) = RelationshipStatus(edge, request, conflict);
                visibleRelationships.Add(new OperationalDependencyCoverageEdge(edge.DependentId, labels[edge.DependentId],
                    edge.DependencyId, labels[edge.DependencyId], kind.ToString(), status, reason,
                    new OperationalDependencyCoverageCitation(edge.Evidence.Source.SnapshotId, edge.Evidence.RecordKey,
                        edge.Evidence.RelationshipType, edge.Evidence.Provenance?.ToString(), edge.Evidence.SourceRule)));
            }
        }

        OperationalDependencyCoverageAssessment assessment = new(1, root.Id, root.Label, request.Environment, request.FromUtc,
            request.ToUtc, graph.Sources.Select(source => new OperationalDependencyCoverageSource(source.Source.ToString(),
                source.SnapshotId, source.SourceVersion, AsUtc(source.RecordedUtc))).ToArray(), classes.AsReadOnly(),
            visibleRelationships.AsReadOnly(), truncated, string.Empty, string.Empty);
        return new OperationalDependencyCoverageResponse(targets, targetsTruncated, assessment with
        {
            DiagramMermaid = OperationalDependencyCoveragePresentation.Diagram(assessment),
            ReportMarkdown = OperationalDependencyCoveragePresentation.Report(assessment, targetsTruncated, graph.Discovery),
        });
    }

    private static bool IsQualified(OperationalDependencyCoverageCheck check, OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyKind kind) =>
        check.Scope == graph.Scope && graph.Sources.Contains(check.Source) && check.ServiceId == request.ServiceId
        && check.Environment.Equals(request.Environment, StringComparison.OrdinalIgnoreCase) && check.Kind == kind
        && check.FromUtc == request.FromUtc && check.ToUtc == request.ToUtc && IsInWindow(check.Source, request)
        && check.CapabilityCoversScope && check.PermissionsVerified
        && check.Outcome is OperationalDependencyCheckOutcome.Absent or OperationalDependencyCheckOutcome.Present
        && !string.IsNullOrWhiteSpace(check.EvidenceRecordId);

    private static List<string> ClassReasons(OperationalDependencyGraph graph, OperationalDependencyCoverageRequest request,
        OperationalDependencyKind kind, bool any, bool current, int checks, bool conflict)
    {
        List<string> result = [];
        if (conflict)
            result.Add("contradictory-observations");
        if (!graph.Sources.Any(source => OperationalDependencyRelationCatalog.CanRepresent(source.Source, kind)))
            result.Add("source-capability-not-established");
        if (graph.Discovery is { PartialCollection: true })
            result.Add("capture-reported-gaps");
        if (graph.Discovery is { PermissionGap: true })
            result.Add("capture-reported-insufficient-permissions");
        if (graph.Discovery is { UnsupportedResources: true })
            result.Add("capture-contains-unsupported-resource-types");
        if (checks == 0)
            result.Add("no-permission-and-environment-verified-check-for-window");
        if (!graph.Sources.Any(source => IsInWindow(source, request)))
            result.Add("no-fresh-source-within-window");
        if (!any && checks == 0)
            result.Add("no-relationship-was-observed-not-proof-of-absence");
        else if (any && !current)
            result.Add("no-fresh-attributed-relationship");
        if (kind == OperationalDependencyKind.ExternalIntegration && checks == 0)
            result.Add("unobserved-external-dependencies-may-exist");
        return result;
    }

    private static (string Status, string Reason) RelationshipStatus(OperationalDependencyEdge edge,
        OperationalDependencyCoverageRequest request, bool conflict)
    {
        if (AsUtc(edge.Evidence.Source.RecordedUtc) is null)
            return (Unknown, "source-observation-time-unavailable");
        if (!IsInWindow(edge.Evidence.Source, request))
            return (Stale, "outside-window-or-past-source-freshness-limit");
        if (conflict)
            return (Unknown, "conflicts-with-an-independent-scoped-check");
        return edge.Evidence.Provenance switch
        {
            ProvenanceKind.ObservedFact => (Verified, "recorded-observation-not-class-completeness"),
            ProvenanceKind.HumanAssertion or ProvenanceKind.DerivedFact
                or ProvenanceKind.DeterministicInference or ProvenanceKind.AiInference => (Inferred, "not-an-independent-observation"),
            _ => (Unknown, "source-relationship-provenance-not-established"),
        };
    }

    internal static bool IsInWindow(OperationalDependencySnapshot source, OperationalDependencyCoverageRequest request) =>
        AsUtc(source.RecordedUtc) is { } observed && observed >= request.FromUtc && observed <= request.ToUtc
        && !ArchitectureInventorySnapshotFreshness.IsStale(observed.UtcDateTime, request.ToUtc.UtcDateTime);

    internal static DateTimeOffset? AsUtc(DateTime? value) => value is DateTime time
        ? new DateTimeOffset(time.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : time.ToUniversalTime())
        : null;

    private static string VerificationFor(OperationalDependencyKind kind) => kind switch
    {
        OperationalDependencyKind.DnsConfiguration => "Verify resolver, zone and forwarding configuration from the selected service network.",
        OperationalDependencyKind.Identity => "Read the service identity bindings and document which providers the collector could access.",
        OperationalDependencyKind.ExternalIntegration => "Reconcile authorized connector configuration with read-only runtime dependency telemetry.",
        OperationalDependencyKind.NetworkAttachment or OperationalDependencyKind.PrivateEndpointTarget =>
            "Read the selected service network interfaces, private endpoint targets and subscription coverage.",
        OperationalDependencyKind.Data => "Read connection metadata without collecting credentials, then reconcile captured data dependencies.",
        _ => "Review authorized service inventory and read-only dependency telemetry for the selected window.",
    };
}
