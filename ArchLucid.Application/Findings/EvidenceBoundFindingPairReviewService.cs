using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Findings;

/// <summary>Resolves one pair from authorized, committed findings without writing or routing any decision.</summary>
public sealed class EvidenceBoundFindingPairReviewService(
    IInfraEvidenceRunReadAccess readAccess,
    IAuthorityQueryService reader,
    IManifestHashService manifestHashService,
    ICloudResourceIdentityDirectory identities)
{
    public sealed record Selection(Guid RunId, Guid FindingsSnapshotId, string FindingId, Guid CloudResourceId)
    {
        public bool IsValid() =>
            RunId != Guid.Empty && FindingsSnapshotId != Guid.Empty && CloudResourceId != Guid.Empty &&
            FindingId is { Length: <= 512 } && !string.IsNullOrWhiteSpace(FindingId);
    }

    /// <summary>HTTP-facing disposition name; keeps Decisioning types off the API assembly.</summary>
    public async Task<string?> ReviewDispositionNameAsync(
        ScopeContext scope,
        Selection left,
        Selection right,
        FindingDeduplicationProposalBinding? proposal,
        CancellationToken ct)
    {
        EvidenceBoundFindingDeduplication.Disposition? disposition =
            await ReviewCoreAsync(scope, left, right, proposal, ct);

        return disposition?.ToString();
    }

    /// <summary>Returns null when either selected run or anchor is unavailable to the caller.</summary>
    public Task<EvidenceBoundFindingDeduplication.Disposition?> ReviewAsync(
        ScopeContext scope,
        Selection left,
        Selection right,
        FindingDeduplicationProposalBinding? proposal,
        CancellationToken ct)
    {
        return ReviewCoreAsync(scope, left, right, proposal, ct);
    }

    private async Task<EvidenceBoundFindingDeduplication.Disposition?> ReviewCoreAsync(
        ScopeContext scope,
        Selection left,
        Selection right,
        FindingDeduplicationProposalBinding? proposal,
        CancellationToken ct)
    {
        EvidenceBoundFindingDeduplication.Proposal? decisioningProposal = proposal is null
            ? null
            : new EvidenceBoundFindingDeduplication.Proposal(
                proposal.LeftSnapshotId,
                proposal.LeftFindingId,
                proposal.LeftCitations,
                proposal.RightSnapshotId,
                proposal.RightFindingId,
                proposal.RightCitations);

        return await ReviewWithDecisioningProposalAsync(scope, left, right, decisioningProposal, ct);
    }

    /// <summary>Returns null when either selected run or anchor is unavailable to the caller.</summary>
    internal async Task<EvidenceBoundFindingDeduplication.Disposition?> ReviewWithDecisioningProposalAsync(
        ScopeContext scope, Selection left, Selection right, EvidenceBoundFindingDeduplication.Proposal? proposal,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ct.ThrowIfCancellationRequested();

        if (!CommittedRunEvidenceBinding.HasExplicitScope(scope) || !left.IsValid() || !right.IsValid())
            return null;

        bool sameRun = left.RunId == right.RunId;

        if (!await readAccess.CanReadRunAsync(scope, left.RunId, ct) ||
            (!sameRun && !await readAccess.CanReadRunAsync(scope, right.RunId, ct)))
            return null;

        if (sameRun && left.FindingsSnapshotId != right.FindingsSnapshotId)
            return null;

        // Neither run's evidence is loaded before both grants and both sealed anchors have been checked.
        ct.ThrowIfCancellationRequested();
        SealedRun? leftSeal = await ReadSealAsync(scope, left, ct);

        if (leftSeal is null)
            return null;

        SealedRun? rightSeal = sameRun ? leftSeal : await ReadSealAsync(scope, right, ct);

        if (rightSeal is null)
            return null;

        ProjectScopeKey project = ProjectScopeKey.From(scope);
        RunDetailDto? leftDetail = await ReadDetailAsync(scope, leftSeal, ct);

        if (leftDetail is null)
            return null;

        RunDetailDto? rightDetail = sameRun ? leftDetail : await ReadDetailAsync(scope, rightSeal, ct);

        if (rightDetail is null)
            return null;

        EvidenceBoundFindingDeduplication.Source? leftSource = await ResolveAsync(scope, project, left, leftDetail, ct);

        if (leftSource is null)
            return EvidenceBoundFindingDeduplication.Disposition.NotComparable;

        EvidenceBoundFindingDeduplication.Source? rightSource = await ResolveAsync(scope, project, right, rightDetail, ct);
        ct.ThrowIfCancellationRequested();
        return rightSource is null
            ? EvidenceBoundFindingDeduplication.Disposition.NotComparable
            : EvidenceBoundFindingDeduplication.Assess(project, leftSource, rightSource, proposal);
    }

    private async Task<SealedRun?> ReadSealAsync(ScopeContext scope, Selection selection, CancellationToken ct)
    {
        RunDetailDto? header = await reader.GetRunDetailForManifestCompareAsync(scope, selection.RunId, ct);

        if (header?.Run is not { } run || !CommittedRunEvidenceBinding.MatchesRun(scope, selection.RunId, run) ||
            run.FindingsSnapshotId != selection.FindingsSnapshotId ||
            run.GraphSnapshotId.GetValueOrDefault() == Guid.Empty ||
            run.ContextSnapshotId.GetValueOrDefault() == Guid.Empty ||
            header.GoldenManifest is not { } manifest ||
            !CommittedRunEvidenceBinding.MatchesManifest(scope, run, manifest) ||
            manifest.ContextSnapshotId != run.ContextSnapshotId)
            return null;

        ManifestDecisionReceiptExportBinder.EnsureSealedManifestHashMatchesOrThrow(
            manifest, selection.RunId.ToString("D"), manifestHashService);
        return new SealedRun(run, manifest);
    }

    private async Task<RunDetailDto?> ReadDetailAsync(ScopeContext scope, SealedRun seal, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        RunDetailDto? detail = await reader.GetRunDetailForCommittedProjectionAsync(scope, seal.Run, seal.Manifest, ct);

        if (detail?.Run is not { } run || !CommittedRunEvidenceBinding.MatchesRun(scope, seal.Run.RunId, run) ||
            !CommittedRunEvidenceBinding.MatchesManifest(scope, run, seal.Manifest) ||
            run.ContextSnapshotId != seal.Manifest.ContextSnapshotId ||
            detail.GraphSnapshot is not { } graph || graph.RunId != run.RunId ||
            graph.GraphSnapshotId != seal.Manifest.GraphSnapshotId || graph.ContextSnapshotId != run.ContextSnapshotId ||
            detail.FindingsSnapshot is not { } findings || findings.RunId != run.RunId ||
            findings.FindingsSnapshotId != seal.Manifest.FindingsSnapshotId ||
            findings.GraphSnapshotId != graph.GraphSnapshotId || findings.ContextSnapshotId != run.ContextSnapshotId ||
            findings.CoverageOutputUnavailable || findings.GenerationStatus != FindingsSnapshotGenerationStatus.Complete)
            return null;

        return detail;
    }

    private async Task<EvidenceBoundFindingDeduplication.Source?> ResolveAsync(
        ScopeContext scope, ProjectScopeKey project, Selection selection, RunDetailDto detail, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Finding[] matches = detail.FindingsSnapshot!.Findings
            .Where(finding => string.Equals(finding.FindingId, selection.FindingId, StringComparison.Ordinal))
            .Take(2)
            .ToArray();

        if (matches is not [Finding finding] || finding.RelatedNodeIds is not [string nodeId] ||
            string.IsNullOrWhiteSpace(nodeId) || finding.EvidenceRefs is not [string citation] ||
            citation is not { Length: > 0 and <= 512 })
            return null;

        GraphNode[] nodes = detail.GraphSnapshot!.Nodes
            .Where(node => string.Equals(node.NodeId, nodeId, StringComparison.Ordinal))
            .Take(2)
            .ToArray();

        if (nodes is not [GraphNode node] || !string.Equals(node.SourceId, citation, StringComparison.Ordinal) ||
            !TryNormalizeArmResource(citation, out string normalizedResource))
            return null;

        CloudResourceIdentityRecord? identity =
            await identities.TryGetByCloudResourceIdInScopeAsync(scope, selection.CloudResourceId, ct);

        if (identity is null || identity.CloudResourceId != selection.CloudResourceId ||
            identity.Provider != CloudProvider.Azure ||
            !string.Equals(identity.ExternalResourceIdNormalized, normalizedResource, StringComparison.Ordinal))
            return null;

        string? assetKey = FindingCorrelationAssetKey.TryFromCloudResource(project, identity);
        return assetKey is null ? null : new(project, assetKey, selection.FindingsSnapshotId, finding, [citation]);
    }

    private static bool TryNormalizeArmResource(string citation, out string normalized)
    {
        normalized = ArmResourceIdNormalizer.Normalize(citation);
        string[] segments = normalized.Split('/');
        return segments.Length >= 9 && segments.Length % 2 == 1 && segments[0].Length == 0 &&
            segments[1] == "subscriptions" && Guid.TryParseExact(segments[2], "D", out Guid subscription) &&
            subscription != Guid.Empty && segments[3] == "resourcegroups" && segments[5] == "providers" &&
            segments.Skip(1).All(segment => segment.Length > 0 && segment is not ("." or "..") &&
                !segment.Any(char.IsWhiteSpace) && segment.IndexOfAny(['?', '#', '%', '\\']) < 0);
    }

    private sealed record SealedRun(RunRecord Run, ManifestDocument Manifest);
}
