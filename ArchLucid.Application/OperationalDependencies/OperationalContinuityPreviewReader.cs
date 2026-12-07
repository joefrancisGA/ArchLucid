using ArchLucid.Contracts.InfraEvidence;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.OperationalDependencies;

public sealed record OperationalContinuityScenarioPackage(OperationalContinuityReceipt Receipt,
    IReadOnlyList<OperationalContinuityChange> Changes, OperationalSafetyPlanningFacts? PlanningFacts = null);

/// <summary>Privileged host port. Scenarios and observations are not supplied by the HTTP request.</summary>
public interface IOperationalContinuityEvidenceSource
{
    Task<OperationalContinuityScenarioPackage?> ReadAsync(OperationalContinuityContext context, CancellationToken cancellationToken);
}

/// <summary>Projects a separately provisioned scenario into the existing coverage artifacts.</summary>
public sealed class OperationalContinuityPreviewReader(
    IOperationalContinuityEvidenceSource source,
    TimeProvider clock,
    OperationalSafetyPolicySettings? safetySettings = null,
    ILogger<OperationalContinuityPreviewReader>? logger = null)
{
    private readonly ILogger<OperationalContinuityPreviewReader> _logger =
        logger ?? NullLogger<OperationalContinuityPreviewReader>.Instance;

    public async Task<OperationalDependencyCoverageAssessment> AppendAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!graph.Scope.IsComplete || !OperationalPublicAccessSimulation.CoverageMatches(graph, request, coverage)
            || !OperationalDependencyCoverageEvaluator.IsInWindow(graph.Snapshot, request)
            || string.IsNullOrWhiteSpace(graph.Snapshot.SourceVersion))
            return coverage;

        var context = new OperationalContinuityContext(graph.Scope, graph.Snapshot, request.ServiceId,
            request.Environment, request.FromUtc, request.ToUtc);
        var package = await source.ReadAsync(context, ct);
        ct.ThrowIfCancellationRequested();
        if (package is null || package.Receipt.Context != context)
            return coverage;

        var preview = OperationalContinuitySimulation.Evaluate(graph, request, coverage, package.Changes,
            package.Receipt, clock.GetUtcNow(), ct);
        if (preview is null)
            return coverage;

        // Signed sources already reject malformed facts; keep the same fail-closed rule for any other reader:
        // invalid planning facts reject the entire continuity preview, not only the facts attachment.
        if (package.PlanningFacts is not null
            && !OperationalSafetyPolicyRules.IsValidPlanningFacts(package.PlanningFacts))
        {
            _logger.LogWarning(
                "Rejecting operational continuity preview for tenant {TenantId} workspace {WorkspaceId} project {ProjectId} snapshot {SnapshotId} service {ServiceId}: planning-facts-invalid.",
                graph.Scope.TenantId,
                graph.Scope.WorkspaceId,
                graph.Scope.ProjectId,
                graph.Snapshot.SnapshotId,
                request.ServiceId);
            return coverage;
        }

        if (package.PlanningFacts is not null)
            preview = preview with { PlanningFacts = package.PlanningFacts };

        const string header = "flowchart TD\n";
        string diagram = coverage.DiagramMermaid;
        if (preview.DiagramMermaid.StartsWith(header, StringComparison.Ordinal) && preview.Scenarios.Count > 0)
        {
            // All model nodes use a distinct prefix, not any caller-provided identifier.
            string inner = preview.DiagramMermaid[header.Length..];
            diagram += "\n    subgraph fnd119_scope[\"Modeled operational continuity (not observed)\"]\n"
                + inner + "    end\n";
        }

        string policySection = "";
        if (safetySettings is not null && preview.Scenarios.Count > 0)
        {
            var pinned = await safetySettings.PinAsync(context, ct);
            policySection = OperationalSafetyPolicyReport.Appendix(pinned, preview);
        }

        return coverage with
        {
            DiagramMermaid = diagram,
            ReportMarkdown = coverage.ReportMarkdown.TrimEnd() + "\n\n---\n\n" + preview.ReportMarkdown + policySection,
        };
    }
}
