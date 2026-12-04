using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Connects the retained-path reader to the conclusion hold without fetching or modifying cloud state.</summary>
internal sealed class TemporalPathConclusionReview(ISecurityEvidencePathRepository paths, IScopeContextProvider scopes)
{
    // A producing adapter must authenticate the manifest and observation receipts before returning them.
    // Repository reads establish retained path identity, not the provenance of historical validity.
    internal sealed record AuthorizedInputs(TemporalPathEvidence.Manifest Manifest, IReadOnlyList<Observation> Observations);

    internal async Task<Assessment> AssessAndMarkAsync(ProjectSnapshotScopeKey scope, Guid pathId, Finding finding,
        Func<ProjectSnapshotScopeKey, Guid, CancellationToken, Task<AuthorizedInputs?>> readAuthorizedEvidence,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(readAuthorizedEvidence);
        ct.ThrowIfCancellationRequested();
        if (pathId == Guid.Empty || !Active(scope.Project))
            return Hold("path-scope-unavailable");

        var path = await paths.TryGetByIdInScopeAsync(scope.Project, pathId, ct);
        ct.ThrowIfCancellationRequested();
        if (!Active(scope.Project) || path is null || path.PathId != pathId || path.SnapshotId != scope.SnapshotId ||
            !scope.Project.Matches(path.TenantId, path.WorkspaceId, path.ProjectId))
            return Hold("retained-path-unavailable");

        var hops = await paths.ListHopsByPathInScopeAsync(scope.Project, pathId, ct);
        ct.ThrowIfCancellationRequested();
        if (!Active(scope.Project))
            return Hold("path-scope-unavailable");
        if (hops.Count is 0 or > MaximumRequirements ||
            hops.Any(hop => hop is null || hop.TenantId != scope.TenantId || hop.PathId != pathId))
            return Hold("retained-path-hops-unavailable");

        var evidence = await readAuthorizedEvidence(scope, pathId, ct);
        ct.ThrowIfCancellationRequested();
        if (!Active(scope.Project))
            return Hold("path-scope-unavailable");
        if (evidence is null)
            return Hold("authorized-temporal-evidence-unavailable");

        var result = TemporalPathEvidence.Assess(scope, new(path, hops), evidence.Manifest, evidence.Observations);
        TemporalConclusionGate.MarkConclusiveFinding(finding, result);
        return result;

        Assessment Hold(string reason)
        {
            var result = new Assessment(Outcome.Unknown, null, null, [], reason);
            TemporalConclusionGate.MarkConclusiveFinding(finding, result);
            return result;
        }
    }

    private bool Active(ProjectScopeKey project)
    {
        var active = scopes.GetCurrentScope();
        return project.Matches(active.TenantId, active.WorkspaceId, active.ProjectId);
    }
}
