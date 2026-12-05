using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Findings;

/// <summary>Checks the publisher's own declared graph-node references before a fresh finding snapshot is saved.</summary>
internal static class AuthorityFindingGraphSelfCheck
{
    internal const string Version = "authority-graph-reference-self-check/v1";
    private const int MaximumReferences = 256;
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    internal static void Record(ScopeContext scope, Guid runId, FindingsSnapshot snapshot, GraphSnapshot graph,
        DateTimeOffset checkedAtUtc)
    {
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty
            || runId == Guid.Empty || snapshot.RunId != runId || graph.RunId != runId
            || snapshot.FindingsSnapshotId == Guid.Empty || graph.GraphSnapshotId == Guid.Empty
            || snapshot.GraphSnapshotId != graph.GraphSnapshotId || snapshot.ContextSnapshotId == Guid.Empty
            || snapshot.ContextSnapshotId != graph.ContextSnapshotId
            || snapshot.GenerationStatus != FindingsSnapshotGenerationStatus.Complete)
            return;

        var uniqueNodes = graph.Nodes.Where(node => node is not null && !string.IsNullOrWhiteSpace(node.NodeId))
            .GroupBy(node => node.NodeId, StringComparer.Ordinal).Where(group => group.Take(2).Count() == 1)
            .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        var uniqueFindings = snapshot.Findings.Concat(snapshot.ChecklistCoverage)
            .Where(finding => finding is not null && !string.IsNullOrWhiteSpace(finding.FindingId))
            .GroupBy(finding => finding.FindingId, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Take(2).Count() == 1)
            .Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (Finding finding in snapshot.Findings)
        {
            if (finding is null || !uniqueFindings.Contains(finding.FindingId)
                || finding.RelatedNodeIds.Count is < 1 or > MaximumReferences
                || finding.Properties.ContainsKey(FindingPropertyKeys.VerificationProvenanceV1))
                continue;

            bool resolved = finding.RelatedNodeIds.All(id => !string.IsNullOrWhiteSpace(id) && uniqueNodes.Contains(id));
            var receipt = new FindingVerificationProvenance(
                VerificationSubjectKind.Finding, finding.FindingId,
                VerificationMethodKind.SelfCheck, VerificationIndependenceKind.SameGenerator,
                resolved ? VerificationEvidenceOutcome.Supported : VerificationEvidenceOutcome.Untestable,
                Version, scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshot.FindingsSnapshotId,
                graph.GraphSnapshotId, null, null, checkedAtUtc.UtcDateTime, null, nameof(Finding.RelatedNodeIds),
                resolved ? "all references resolved uniquely" : "missing or ambiguous reference",
                "Checks only graph references in this publication's own snapshot. It does not verify the finding claim, establish freshness of external evidence, or constitute independent or human review.");

            finding.Properties.TryAdd(FindingPropertyKeys.VerificationProvenanceV1, JsonSerializer.Serialize(receipt, Wire));
        }
    }
}
