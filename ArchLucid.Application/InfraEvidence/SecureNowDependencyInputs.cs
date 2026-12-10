using System.Collections.Immutable;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Resolves the concrete inputs required by the scoped SecureNow incremental coordinator.</summary>
public sealed class SecureNowDependencyInputs(
    AnalysisDependencyConfiguration configuration,
    IAzureInventorySnapshotRepository snapshots,
    ISecurityEvidencePathRepository paths,
    ISecurityEvidencePathSearchCoverageRepository searchCoverage,
    ISecurityAssetAssertionResolver assertions,
    ISecurityEvidencePathRankRepository ranks,
    IRemediationPatternRepository remediationPatterns,
    IAnalysisRecoveryRepository checkpoints,
    IArchitectureDiagramReconciliationRepository reconciliations,
    TimeProvider clock, ISecurityEvidenceCutPointRepository? cutPoints = null,
    ISecurityEvidencePathRoutingRepository? routing = null)
{
    internal async Task<SecureNowDependencyVersions> ConfigurationAsync(ProjectScopeKey scope, Guid snapshotId, CancellationToken ct)
    {
        DateTime asOfUtc = clock.UtcNowDateTime();
        IReadOnlySet<Guid> assertionIds =
            await assertions.GetActiveCrownJewelAssertionIdsAsync(scope, asOfUtc, ct)
            ?? ImmutableHashSet<Guid>.Empty;
        IReadOnlySet<Guid> declaredInfluenceAssertionIds =
            await assertions.GetActiveDeclaredInfluenceAssertionIdsAsync(scope, asOfUtc, ct)
            ?? ImmutableHashSet<Guid>.Empty;
        var weights = await ranks.TryGetWeightsAsync(scope.TenantId, ct);
        var patterns = await remediationPatterns.ListApprovedVersionsForTenantAsync(scope.TenantId, ct);

        var diagrams = await reconciliations.ListBySnapshotAsync(scope.TenantId, snapshotId, ct);
        string settings = configuration.ForSecureNow();
        string pathsVersion = AnalysisDependencyFingerprint.Digest(new
        {
            Engine = typeof(SecureNowDependencyInputs).Module.ModuleVersionId,
            Settings = settings
        });
        string ranking = AnalysisDependencyFingerprint.Digest(new
        {
            Paths = pathsVersion,
            Assertions = assertionIds.Order().ToArray(),
            DeclaredInfluenceAssertions = declaredInfluenceAssertionIds.Order().ToArray(),
            Weights = weights,
        });
        string cuts = AnalysisDependencyFingerprint.Digest(new
        {
            Ranking = ranking,
            Patterns = patterns.Select(item => AnalysisDependencyFingerprint.Digest(item)).Order(StringComparer.Ordinal).ToArray()
        });
        string drift = AnalysisDependencyFingerprint.Digest(new
        {
            Paths = pathsVersion,
            Diagrams = diagrams.Select(item => AnalysisDependencyFingerprint.Digest(item)).Order(StringComparer.Ordinal).ToArray()
        });

        return new SecureNowDependencyVersions(pathsVersion, ranking, cuts, drift) { PathsSettingsSha256 = settings };
    }

    internal async Task<string?> ReadGraphOutputWitnessAsync(ScopeContext scope, Guid snapshotId, string stage, CancellationToken ct)
    {
        ProjectSnapshotScopeKey key = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), snapshotId);

        if (stage == "securenow.ranking")
        {
            var rows = await ranks.ListBySnapshotAsync(key, ct);

            return AnalysisDependencyFingerprint.Digest(rows.OrderBy(row => row.PathId).ToArray());
        }

        if (stage == "securenow.cut_point" && cutPoints is not null)
        {
            var rows = await cutPoints.ListBySnapshotAsync(key, ct);

            return AnalysisDependencyFingerprint.Digest(rows.OrderBy(row => row.CutPointId).ToArray());
        }

        if (stage == "securenow.routing" && routing is not null)
        {
            List<SecurityEvidencePathRoutingRecord> routes = [];
            var rows = await paths.ListBySnapshotAsync(key, ct);

            foreach (SecurityEvidencePathRecord row in rows)
                routes.AddRange(await routing.ListByPathIdInScopeAsync(ProjectScopeKey.From(scope), row.PathId, ct));

            return AnalysisDependencyFingerprint.Digest(routes.OrderBy(row => row.RoutingRowId).ToArray());
        }

        PathKind? kind = stage switch
        {
            "securenow.privilege" => PathKind.Privilege,
            "securenow.reachability" => PathKind.IntendedReachability,
            "securenow.toxic" => PathKind.ToxicCombination,
            "securenow.capability_flow" => PathKind.CapabilityToFlow,
            "securenow.shared_control" => PathKind.SharedControlBlastRadius,
            "securenow.drift" => PathKind.FourRealityDrift,
            _ => null,
        };

        if (kind is null && stage != AnalysisDependencyGraphs.Carry)
            return null;

        var scopedPaths = await paths.ListWithHopsBySnapshotAsync(key, ct);

        return AnalysisDependencyFingerprint.Digest(scopedPaths.Where(row => kind is { } selected
                ? row.Path.PathKind == selected : CarryForwardPathKind(row.Path.PathKind))
            .OrderBy(row => row.Path.PathId)
            .Select(row => new { row.Path, Hops = row.Hops.OrderBy(hop => hop.HopOrdinal).ToArray() }).ToArray());
    }

    internal async Task<string?> CarryForwardRejectionAsync(ScopeContext scope, AzureInventorySnapshotRecord target,
        Guid sourceId, string version, int maxAgeHours, CancellationToken ct) =>
        (await VerifyCarryForwardAsync(scope, target, sourceId, version, maxAgeHours, ct)).Rejection;

    internal async Task<(string? Rejection, SecureNowDependencyReceipt? Receipt)> VerifyCarryForwardAsync(
        ScopeContext scope, AzureInventorySnapshotRecord target, Guid sourceId, string version, int maxAgeHours, CancellationToken ct)
    {
        AzureInventorySnapshotRecord? source = await snapshots.TryGetBySnapshotIdAsync(scope, sourceId, ct);

        if (source is null || !Eligible(source, maxAgeHours) || !Eligible(target, maxAgeHours))
            return ("incomplete_or_stale_inventory", null);

        if (!string.Equals(source.SubscriptionId, target.SubscriptionId, StringComparison.OrdinalIgnoreCase)
            || !source.ContentHashSha256!.SequenceEqual(target.ContentHashSha256!))
            return ("changed_inventory", null);

        // Zero observed paths is still a dependency on the entire captured search domain.
        // A same-content diff is not an absence proof across collector or scope changes.

        if (!KnownDomain(scope, source) || !KnownDomain(scope, target))
            return ("negative_dependency_domain_unknown", null);

        string domain = Evidence(source);

        if (!string.Equals(domain, Evidence(target), StringComparison.Ordinal))
            return ("negative_dependency_domain_changed", null);

        var key = new AnalysisRecoveryStageKey(ProjectScopeKey.From(scope), "securenow", sourceId, "job");
        AnalysisRecoveryClaim? predecessor = await checkpoints.ReadAsync(key, ct);

        if (predecessor is not { State: "succeeded", ResultReference: { } reference } ||
            !reference.StartsWith('{'))
            return ("source_lineage_missing", null);

        SecureNowDependencyReceipt? receipt = ParseReceipt(reference);

        if (receipt is not { Schema: SecureNowDependencyReceipt.CurrentSchema } || receipt.SnapshotId != sourceId ||
            !string.Equals(receipt.Configuration, version, StringComparison.Ordinal) ||
            !string.Equals(receipt.Evidence, domain, StringComparison.Ordinal))
            return ("source_lineage_incompatible", null);

        var witness = await ReadPathWitnessAsync(scope, sourceId, ct);

        return witness is not null && witness.Value.Digest == receipt.Paths
            ? (null, receipt) : ("source_outputs_missing_or_changed", null);
    }

    internal async Task<string?> VerifyReportReceiptAsync(ScopeContext scope, AzureInventorySnapshotRecord snapshot,
        string reference, CancellationToken ct) =>
        (await ReadVerifiedReportReceiptAsync(scope, snapshot, reference, ct)).Rejection;

    internal async Task<(string? Rejection, SecureNowDependencyReceipt? Receipt)> ReadVerifiedReportReceiptAsync(
        ScopeContext scope, AzureInventorySnapshotRecord snapshot, string reference, CancellationToken ct)
    {
        var receipt = ParseReceipt(reference);

        if (receipt is null)
            return ("dependency_receipt_invalid", null);

        if (!MatchesEvidence(receipt, snapshot))
            return ("stale_inventory_binding", null);

        var witness = await ReadPathWitnessAsync(scope, snapshot.SnapshotId, ct);

        return witness is null || witness.Value.Digest != receipt.Paths
            ? ("stale_path_outputs", null) : (null, receipt);
    }

    internal async Task<SecureNowDependencyReceipt?> CreateReceiptAsync(ScopeContext scope,
        AzureInventorySnapshotRecord snapshot, string version, int maxAgeHours, bool complete, CancellationToken ct)
    {
        if (!complete || !Eligible(snapshot, maxAgeHours))
            return null;

        var witness = await ReadPathWitnessAsync(scope, snapshot.SnapshotId, ct);

        return witness is null ? null : new SecureNowDependencyReceipt(SecureNowDependencyReceipt.CurrentSchema, snapshot.SnapshotId, Evidence(snapshot), version, witness.Value.Digest);
    }

    private static bool KnownDomain(ScopeContext scope, AzureInventorySnapshotRecord snapshot) =>
        snapshot.TenantId != Guid.Empty && snapshot.WorkspaceId != Guid.Empty && snapshot.ProjectId != Guid.Empty
        && snapshot.TenantId == scope.TenantId && snapshot.WorkspaceId == scope.WorkspaceId && snapshot.ProjectId == scope.ProjectId
        && !string.IsNullOrWhiteSpace(snapshot.SubscriptionId)
        && !string.IsNullOrWhiteSpace(snapshot.CaptureVersion) && !string.IsNullOrWhiteSpace(snapshot.CollectorVersion)
        && (snapshot.CaptureMethod is AzureInventoryCaptureMethod.CustomerScript or AzureInventoryCaptureMethod.HostedReader)
        && snapshot.ResourceCount >= 0 && snapshot.RelationshipCount >= 0;

    // Capture time binds the execution separately. Scope, collection contract, and cardinalities bind the
    // negative search domain even when the result witness contains no path rows.
    internal static string Evidence(AzureInventorySnapshotRecord snapshot) => AnalysisDependencyFingerprint.Digest(new
    {
        snapshot.TenantId, snapshot.WorkspaceId, snapshot.ProjectId, snapshot.CaptureMethod,
        snapshot.ResourceCount, snapshot.RelationshipCount,
        snapshot.SubscriptionId, snapshot.ContentHashSha256, snapshot.CaptureVersion, snapshot.CollectorVersion,
        snapshot.CaptureStatus, snapshot.ErrorCount, snapshot.WarningCount, snapshot.CompletenessScore
    });

    internal bool Eligible(AzureInventorySnapshotRecord snapshot, int maxAgeHours)
    {
        DateTime now = clock.UtcNowDateTime();

        return snapshot is { CaptureStatus: AzureInventoryCaptureStatus.Succeeded, ErrorCount: 0, WarningCount: 0,
                   CompletenessScore: 1m, ContentHashSha256.Length: 32, CapturedUtc: DateTime captured }
               && captured <= now && now - captured < TimeSpan.FromHours(Math.Clamp(maxAgeHours, 1, 720));
    }

    internal async Task<(SecureNowDependencyReceipt Receipt, string RecoveryVersion, Guid[] Paths)?> ReadHistoricalWitnessAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken ct)
    {
        var witness = await ReadHistoricalPathWitnessAsync(scope, snapshotId, ct);

        return witness is { } value ? (value.Receipt, value.RecoveryVersion,
            value.Rows.Select(row => row.Path.PathId).ToArray()) : null;
    }

    internal async Task<(AzureInventorySnapshotRecord Capture, SecureNowDependencyReceipt Receipt,
        string RecoveryVersion, SecurityEvidencePathWithHops[] Rows)?> ReadHistoricalPathWitnessAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken ct)
    {
        var project = ProjectScopeKey.From(scope);
        AzureInventorySnapshotRecord? snapshot = await snapshots.TryGetBySnapshotIdAsync(scope, snapshotId, ct);

        // Freshness is not evidence of historical correctness. Verify the originally captured identity, not its current age.

        if (snapshot is not { CaptureStatus: AzureInventoryCaptureStatus.Succeeded, ErrorCount: 0, WarningCount: 0,
                CompletenessScore: 1m, ContentHashSha256.Length: 32, CapturedUtc: not null }
            || snapshot.SnapshotId != snapshotId || !project.Matches(snapshot.TenantId, snapshot.WorkspaceId, snapshot.ProjectId))
            return null;

        var claim = await checkpoints.ReadAsync(new AnalysisRecoveryStageKey(project, "securenow", snapshotId, "job"), ct);

        if (claim is not { State: "succeeded", ResultReference: { } reference } || !IsDigest(claim.InputVersion) ||
            ParseReceipt(reference) is not { } receipt || !MatchesEvidence(receipt, snapshot) || !IsDigest(receipt.Configuration))
            return null;

        var witness = await ReadPathWitnessAsync(scope, snapshotId, ct);

        return witness is not null && witness.Value.Digest == receipt.Paths
            ? (snapshot, receipt, claim.InputVersion, witness.Value.Rows) : null;
    }

    internal async Task<SecurityEvidencePathWithHops[]?> ReadPathsMatchingReceiptAsync(
        ScopeContext scope, SecureNowDependencyReceipt receipt, CancellationToken ct)
    {
        var witness = await ReadPathWitnessAsync(scope, receipt.SnapshotId, ct);
        return witness is { } value && value.Digest == receipt.Paths ? value.Rows : null;
    }

    private async Task<(string Digest, SecurityEvidencePathWithHops[] Rows)?> ReadPathWitnessAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken ct)
    {
        if ((await searchCoverage.ListBySnapshotAsync(scope, snapshotId, ct)).Count != 0)
            return null;

        IReadOnlyList<SecurityEvidencePathWithHops> source = await paths.ListWithHopsBySnapshotAsync(
            ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), snapshotId), ct);
        var rows = source.Where(row => CarryForwardPathKind(row.Path.PathKind)).OrderBy(row => row.Path.PathId).ToArray();
        var witnesses = rows
            .Select(row => new { row.Path.PathId, row.Path.CanonicalHopHashSha256, row.Path.PathKind,
                row.Path.CrownJewelAssertionId, row.Path.PathConfidenceBand,
                Hops = row.Hops.OrderBy(hop => hop.HopOrdinal).ToArray() }).ToArray();

        return (AnalysisDependencyFingerprint.Digest(witnesses), rows);
    }

    private static bool MatchesEvidence(SecureNowDependencyReceipt receipt, AzureInventorySnapshotRecord snapshot) =>
        receipt.Schema == SecureNowDependencyReceipt.CurrentSchema && receipt.SnapshotId == snapshot.SnapshotId && receipt.Evidence == Evidence(snapshot);

    private static SecureNowDependencyReceipt? ParseReceipt(string reference)
    {
        if (!reference.StartsWith('{'))
            return null;

        try
        {
            return JsonSerializer.Deserialize<SecureNowDependencyReceipt>(reference);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static bool CarryForwardPathKind(PathKind kind) => kind is PathKind.Privilege or PathKind.IntendedReachability
        or PathKind.ToxicCombination or PathKind.CapabilityToFlow or PathKind.SharedControlBlastRadius;
}
