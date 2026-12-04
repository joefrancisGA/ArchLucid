using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Contracts.Requests;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Architecture;

/// <inheritdoc/>
public sealed partial class ArchitectureRunProvenanceService(
    IRunDetailQueryService runDetailQueryService,
    IArchitectureRequestRepository requestRepository,
    IEvidenceBundleRepository evidenceBundleRepository,
    IDecisionNodeRepository decisionNodeRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    IScopeContextProvider scopes) : IArchitectureRunProvenanceService
{
    private readonly IRunDetailQueryService _runDetailQueryService = runDetailQueryService.ThrowIfNull();

    private readonly IDecisionNodeRepository
        _decisionNodeRepository = decisionNodeRepository.ThrowIfNull();

    private readonly IEvidenceBundleRepository _evidenceBundleRepository =
        evidenceBundleRepository.ThrowIfNull();

    private readonly IArchitectureRequestRepository _requestRepository = requestRepository.ThrowIfNull();

    /// <inheritdoc/>
    public async Task<ArchitectureRunProvenanceGraph?> GetProvenanceAsync(string runId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArchitectureRunDetail? detail = await _runDetailQueryService.GetRunDetailAsync(runId, cancellationToken);
        if (detail is null)
            return null;
        if (detail.HasBrokenManifestReference)
            return null;
        var holds = await ReadTemporalHoldsAsync(runId, detail, cancellationToken);
        ArchitectureRequest? request = await _requestRepository.GetByIdAsync(detail.Run.RequestId, cancellationToken);
        EvidenceBundle? bundle = await TryResolveEvidenceBundleAsync(detail, _evidenceBundleRepository, cancellationToken);
        string canonicalRunId = AnalysisRunIdCanonicalization.CanonicalRunIdForLookup(runId);
        IReadOnlyList<DecisionNode> decisionNodes = DecisionRecordMapper.ToDomain(
            await AnalysisRunIdCanonicalization.LoadDecisionNodesByRunIdAsync(
                _decisionNodeRepository,
                canonicalRunId,
                cancellationToken).ConfigureAwait(false));
        return BuildGraph(detail, request, bundle, decisionNodes, holds);
    }

    private async Task<IReadOnlyDictionary<string, string>> ReadTemporalHoldsAsync(
        string requestedRun, ArchitectureRunDetail detail, CancellationToken ct)
    {
        var holds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (detail.Run.FindingsSnapshotId is not Guid snapshotId)
            return holds; // Legacy run without a findings snapshot is not proof of coherence.

        var scope = scopes.GetCurrentScope();
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty ||
            snapshotId == Guid.Empty || !Guid.TryParse(requestedRun, out Guid runId) ||
            !Guid.TryParse(detail.Run.RunId, out Guid detailRunId) || detailRunId != runId)
            throw new ConflictException("The review findings snapshot could not be bound to the current run and project.");

        var snapshot = await findingsSnapshotRepository.GetByIdAsync(scope, snapshotId, ct);
        if (snapshot is null || snapshot.RunId != runId || snapshot.FindingsSnapshotId != snapshotId || snapshot.CoverageOutputUnavailable)
            throw new ConflictException("The review findings snapshot is unavailable for provenance.");

        foreach (var finding in snapshot.Findings)
        {
            if (string.IsNullOrWhiteSpace(finding.FindingId) || FindingTemporalConclusionHold.Read(finding) is not { } hold)
                continue;
            string id = finding.FindingId.Trim();
            if (!holds.ContainsKey(id) || hold == FindingTemporalConclusionHold.Incompatible)
                holds[id] = hold;
        }
        return holds;
    }

    private static async Task<EvidenceBundle?> TryResolveEvidenceBundleAsync(ArchitectureRunDetail detail, IEvidenceBundleRepository bundles,
        CancellationToken cancellationToken)
    {
        string? bundleRef = detail.Tasks.Select(t => t.EvidenceBundleRef).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r));
        if (string.IsNullOrWhiteSpace(bundleRef))
            return null;
        return await bundles.GetByIdAsync(bundleRef, cancellationToken);
    }
}
