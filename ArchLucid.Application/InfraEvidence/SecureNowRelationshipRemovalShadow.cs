using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Http;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only comparison for one nominated versioned target. Never supplies a reuse or publication decision.</summary>
public sealed class SecureNowRelationshipRemovalShadow(
    IConfiguration configuration,
    IInventoryChangeJournal journal,
    IAzureInventorySnapshotRepository snapshots,
    SecureNowDependencyInputs inputs,
    IProjectScopedOperationalSecurityFindingRepository findings,
    TimeProvider clock,
    ILogger<SecureNowRelationshipRemovalShadow> logger)
{
    internal const string SnapshotKey = SecureNowArchitectNeighborhoodOptions.SectionName + ":RelationshipRemovalShadowSnapshotId";
    internal static TimeSpan RequiredRemaining => TimeSpan.FromSeconds(6);
    private static readonly TimeSpan ShadowTimeout = TimeSpan.FromSeconds(1);
    private const int MaxPaths = 100;
    private const int MaxResources = 128;
    private const int MaxRelationships = 512;

    private static readonly Action<ILogger, Guid, Guid?, string, string, Exception?> Report =
        LoggerMessage.Define<Guid, Guid?, string, string>(LogLevel.Information,
            new EventId(8425, "SecureNowRelationshipRemovalShadow"),
            "SecureNow relationship removal shadow. SnapshotId={SnapshotId} DiffId={DiffId} Outcome={Outcome} Reason={Reason}");

    internal bool IsSelected(Guid targetId) => targetId != Guid.Empty
        && Guid.TryParseExact(configuration[SnapshotKey], "D", out Guid nominated) && nominated == targetId;

    internal async Task ObserveAsync(ScopeContext scope, AzureInventorySnapshotRecord target, Guid prior,
        AzureInventoryDiffComputeResult diff, SecureNowDependencyReceipt full, int maxAgeHours, CancellationToken ct)
    {
        if (!IsSelected(target.SnapshotId) || ct.IsCancellationRequested)
            return;

        using OutboundOperationDeadline deadline = new(clock, ShadowTimeout, ct);
        Comparison result;
        try
        {
            result = await CompareAsync(scope, target, prior, diff, full, maxAgeHours, deadline.Token).ConfigureAwait(false);
            if (deadline.IsExpired)
                result = Hold("shadow_budget_exhausted");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (OperationCanceledException)
        {
            result = Hold(deadline.IsExpired ? "shadow_budget_exhausted" : "shadow_read_cancelled");
        }
        catch (Exception)
        {
            // An unavailable advisory read must not fault or change the authoritative checkpoint.
            result = Hold("shadow_unavailable");
        }

        if (ct.IsCancellationRequested)
            return;

        try
        {
            Report(logger, target.SnapshotId, diff.DiffId, result.Outcome, result.Reason, null);
        }
        catch (Exception)
        {
            // An optional diagnostic sink cannot block completion.
        }
    }

    internal sealed record Comparison(string Outcome, string Reason);
    private static Comparison Hold(string reason) => new("inconclusive", reason);
    private static Comparison Mismatch(string reason) => new("mismatch", reason);

    internal async Task<Comparison> CompareAsync(ScopeContext scope, AzureInventorySnapshotRecord target, Guid prior,
        AzureInventoryDiffComputeResult diff, SecureNowDependencyReceipt full, int maxAgeHours, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var project = ProjectScopeKey.From(scope);
        if (prior == Guid.Empty || prior == target.SnapshotId
            || !project.Matches(target.TenantId, target.WorkspaceId, target.ProjectId) || !inputs.Eligible(target, maxAgeHours)
            || full.Schema != SecureNowDependencyReceipt.CurrentSchema || full.SnapshotId != target.SnapshotId
            || full.Evidence != SecureNowDependencyInputs.Evidence(target)
            || !Guid.TryParseExact(target.SubscriptionId, "D", out Guid subscription) || subscription == Guid.Empty
            || target.ResourceCount > MaxResources || target.RelationshipCount > MaxRelationships)
            return Hold("target_binding_or_size");

        if (diff is not { Succeeded: true, ConsumerFanOutSucceeded: true, DiffId: { } diffId,
                Changes: [{ ChangeType: AzureInventoryChangeType.RelationshipRemoved } change] }
            || diffId == Guid.Empty || change.ChangeId == Guid.Empty || change.SnapshotAId != prior
            || change.SnapshotBId != target.SnapshotId || !Equal(change.Property, GraphEdgeTypes.ConnectsTo)
            || string.IsNullOrWhiteSpace(change.AzureResourceId) || string.IsNullOrWhiteSpace(change.OldValue)
            || change.NewValue is not null)
            return Hold("not_one_supported_removal");

        var targetKey = ProjectSnapshotScopeKey.Create(project, target.SnapshotId);
        var maximumAge = TimeSpan.FromHours(Math.Clamp(maxAgeHours, 1, 720));
        var window = await new SecureNowReassessmentJournalWindow(journal, clock).ReadAsync(targetKey,
            prior, subscription, [diffId], maximumAge, maximumAge, ct).ConfigureAwait(false);
        if (window.Rejection is not null || !window.WholeScopeRequired
            || window.Transitions is not [{ Changes: [{ } recorded] } transition]
            || transition.ObservedUtc.UtcDateTime != target.CapturedUtc
            || recorded.ChangeId != change.ChangeId || recorded.Kind != change.ChangeType
            || recorded.CloudResourceId != change.CloudResourceId || !Equal(recorded.AzureResourceId, change.AzureResourceId)
            || recorded.Provenance != change.ProvenanceKind)
            return Hold("exact_journal_receipt_unverified");

        var source = await inputs.ReadHistoricalPathWitnessAsync(scope, prior, ct).ConfigureAwait(false);
        if (source is not { } existing || existing.Receipt.Configuration != full.Configuration
            || !inputs.Eligible(existing.Capture, maxAgeHours) || !Equal(existing.Capture.SubscriptionId, target.SubscriptionId)
            || existing.Capture.CapturedUtc >= target.CapturedUtc
            || existing.Capture.ResourceCount > MaxResources || existing.Capture.RelationshipCount > MaxRelationships)
            return Hold("predecessor_receipt_unverified");

        var before = await SecureNowAnalysisRun.LoadAsync(snapshots, scope, prior, ct).ConfigureAwait(false);
        var after = await SecureNowAnalysisRun.LoadAsync(snapshots, scope, target.SnapshotId, ct).ConfigureAwait(false);
        if (before is null || after is null || !IsBound(before, existing.Capture, project)
            || !IsBound(after, target, project))
            return Hold("capture_details_unverified");

        if (!before.Snapshot.Relationships.Any(edge => edge.ProvenanceKind == ProvenanceKind.ObservedFact
                && RemovedEdge(edge.RelationshipType, edge.FromAzureResourceId, edge.ToAzureResourceId))
            || after.Snapshot.Relationships.Any(edge =>
                RemovedEdge(edge.RelationshipType, edge.FromAzureResourceId, edge.ToAzureResourceId)))
            return Hold("observed_edge_removal_unverified");

        var armIds = after.CloudResourceIdsByArmId;
        if (!armIds.ContainsKey(change.AzureResourceId) || !armIds.ContainsKey(change.OldValue))
            return Hold("endpoint_binding_unverified");

        var affected = SecureNowArchitectNeighborhoodExpander.Expand(after.Snapshot, [change], after);
        var priorRows = existing.Rows.Where(row => row.Path.PathKind == PathKind.IntendedReachability).ToArray();
        if (affected.Count == 0 || priorRows.Length > MaxPaths
            || !priorRows.Any(row => row.Hops.Any(hop => hop.ProvenanceKind == ProvenanceKind.ObservedFact
                && RemovedEdge(hop.EdgeType, hop.FromNodeId, hop.ToNodeId))))
            return Hold("no_verified_affected_predecessor_path");

        var projected = await ReadProjectionAsync(project, prior, target.SnapshotId, priorRows, ct,
            row => !SecureNowArchitectNeighborhoodFilter.PathTouchesSeeds(row.Hops, affected, armIds)).ConfigureAwait(false);
        if (projected is null)
            return Hold("prior_finding_or_evidence_unverified");

        var graph = InventoryReachabilityPathGraph.Build(after.Snapshot, after);
        // Do not pay for a continuation in the shadow. A capped enumeration cannot produce a parity verdict.
        var local = IntendedReachabilityPathEnumerator.EnumerateWithLimits(graph, new PrivilegePathEngineOptions(),
            SecureNowArchitectEngineRunScope.Neighborhood(affected), ct);
        if (local.LimitHits.Count != 0)
            return Hold("shadow_traversal_incomplete");

        foreach (var candidate in local.Candidates)
        {
            ct.ThrowIfCancellationRequested();
            var hops = ReachabilityPathMaterializer.BuildHopRecords(project.TenantId, Guid.Empty, target.SnapshotId, candidate.Hops);
            byte[] hash = SecurityEvidencePathCanonicalHash.ComputeSha256(hops);
            var item = IntendedReachabilityEngine.ProjectFinding(
                candidate,
                Guid.Empty,
                target.SnapshotId,
                target.SubscriptionId,
                hash,
                after.Snapshot);
            if (!projected.TryAdd(item.SourceFindingId, new(
                    SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand(hops), item.CloudResourceId,
                    item.ExternalResourceId?.Trim(), item.ResourceType?.Trim(), item.Title.Trim(), item.Description?.Trim(),
                    item.Severity?.Trim(), item.BusinessCriticality?.Trim(), item.BlastRadius?.Trim())))
                return Hold("ambiguous_shadow_output");
        }

        var authoritative = await inputs.ReadPathsMatchingReceiptAsync(scope, full, ct).ConfigureAwait(false);
        if (authoritative is null)
            return Hold("full_path_receipt_changed");

        var fullRows = authoritative.Where(row => row.Path.PathKind == PathKind.IntendedReachability).ToArray();
        if (fullRows.Length > MaxPaths)
            return Hold("full_path_limit");
        var actual = await ReadProjectionAsync(project, target.SnapshotId, target.SnapshotId, fullRows, ct).ConfigureAwait(false);
        if (actual is null)
            return Hold("full_finding_or_evidence_unverified");

        if (actual.Count != projected.Count || actual.Keys.Any(key => !projected.ContainsKey(key)))
            return Mismatch("path_or_hop_evidence_mismatch");

        return actual.All(pair => pair.Value == projected[pair.Key])
            ? new("equivalent", "intended_reachability_and_linked_findings")
            : Mismatch("finding_projection_mismatch");

        bool RemovedEdge(string kind, string from, string to) =>
            Equal(kind, change.Property) && Equal(from, change.AzureResourceId) && Equal(to, change.OldValue);
    }

    private async Task<Dictionary<string, Finding>?> ReadProjectionAsync(ProjectScopeKey project, Guid from, Guid target,
        SecurityEvidencePathWithHops[] paths, CancellationToken ct, Func<SecurityEvidencePathWithHops, bool>? retain = null)
    {
        Dictionary<string, Finding> result = new(StringComparer.Ordinal);
        if (paths.Length == 0)
            return result;

        var byPath = await findings.ListFindingIdsBySnapshotInScopeAsync(project, from, ct).ConfigureAwait(false);
        List<Guid> ids = [];
        HashSet<Guid> idSet = new();
        foreach (var path in paths)
        {
            if (!byPath.TryGetValue(path.Path.PathId, out var linked) || linked is not [{ } id] || id == Guid.Empty)
                return null;
            if (!idSet.Add(id))
                return null;
            ids.Add(id);
        }
        var rows = await findings.ListByIdsInScopeAsync(project, ids, ct).ConfigureAwait(false);
        if (rows.Count != ids.Count)
            return null;

        HashSet<Guid> rowIdSet = new();
        foreach (var row in rows)
        {
            if (!idSet.Contains(row.FindingId) || !rowIdSet.Add(row.FindingId))
                return null;
        }

        var byId = rows.ToDictionary(row => row.FindingId);
        for (int index = 0; index < paths.Length; index++)
        {
            ct.ThrowIfCancellationRequested();
            var path = paths[index];
            if (path.Path.SnapshotId != from || !project.Matches(path.Path.TenantId, path.Path.WorkspaceId, path.Path.ProjectId)
                || !byId.TryGetValue(ids[index], out var finding) || !project.Matches(finding.TenantId, finding.WorkspaceId, finding.ProjectId)
                || finding.PathId != path.Path.PathId || finding.Provider != CloudProvider.Azure
                || finding.SourceSystem != SecureNowArchitectConstants.SourceSystem || finding.ControlId != SecureNowArchitectConstants.IntendedReachabilityControlId
                || finding.RawEvidenceReference != $"snapshot:{from:D}" || path.Path.CanonicalHopHashSha256 is not { Length: 32 } recorded
                || !TryRebindHops(path, project.TenantId, from, target, out var rebound))
                return null;
            var expected = SecurityEvidencePathCanonicalHash.ComputeSha256(path.Hops);
            if (!recorded.AsSpan().SequenceEqual(expected) || !Equal(finding.SourceFindingId, Convert.ToHexStringLower(expected)))
                return null;
            // Even findings removed from the candidate must bind to the verified predecessor before being excluded.
            if (retain is not null && !retain(path))
                continue;

            var hash = Convert.ToHexStringLower(SecurityEvidencePathCanonicalHash.ComputeSha256(rebound));
            if (!result.TryAdd(hash, new(path.Path.PathConfidenceBand, finding.CloudResourceId, finding.ExternalResourceId,
                    finding.ResourceType, finding.Title, finding.Description, finding.Severity, finding.BusinessCriticality, finding.BlastRadius)))
                return null;
        }
        return result;
    }

    private static bool TryRebindHops(SecurityEvidencePathWithHops row, Guid tenant, Guid from, Guid target,
        out IReadOnlyList<SecurityEvidencePathHopRecord> rebound)
    {
        rebound = [];
        if (row.Hops.Count is < 1 or > 32)
            return false;
        var hops = row.Hops.OrderBy(hop => hop.HopOrdinal).ToArray();
        for (int i = 0; i < hops.Length; i++)
        {
            var hop = hops[i];
            if (hop.TenantId != tenant || hop.PathId != row.Path.PathId || hop.HopOrdinal != i + 1
                || hop.EvidenceReference != ReachabilityPathMaterializer.EvidenceReference(from, hop.EdgeType, hop.FromNodeId, hop.ToNodeId))
                return false;
        }
        // These records only generate comparison keys. No original or projected attestations are written.
        rebound = hops.Select(hop => new SecurityEvidencePathHopRecord
        {
            HopOrdinal = hop.HopOrdinal, FromNodeId = hop.FromNodeId, ToNodeId = hop.ToNodeId, EdgeType = hop.EdgeType,
            ProvenanceKind = hop.ProvenanceKind, HopConfidenceBand = hop.HopConfidenceBand, InferenceSource = hop.InferenceSource,
            EvidenceReference = ReachabilityPathMaterializer.EvidenceReference(target, hop.EdgeType, hop.FromNodeId, hop.ToNodeId),
        }).ToArray();
        return true;
    }

    private static bool IsBound(SecureNowAnalysisSnapshot detail, AzureInventorySnapshotRecord header, ProjectScopeKey project) =>
        detail.Snapshot is { } snapshot && snapshot.Header.SnapshotId == header.SnapshotId
        && project.Matches(snapshot.Header.TenantId, snapshot.Header.WorkspaceId, snapshot.Header.ProjectId)
        && snapshot.Header.CapturedUtc == header.CapturedUtc
        && SecureNowDependencyInputs.Evidence(snapshot.Header) == SecureNowDependencyInputs.Evidence(header)
        && snapshot.Resources.Count <= MaxResources && snapshot.Relationships.Count <= MaxRelationships
        && snapshot.Properties.Count <= 4096 && snapshot.Tags.Count <= 2048;

    private static bool Equal(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private sealed record Finding(PathConfidenceBand Confidence, Guid? Asset, string? ExternalAsset, string? ResourceType,
        string Title, string? Description, string? Severity, string? Criticality, string? BlastRadius);
}
