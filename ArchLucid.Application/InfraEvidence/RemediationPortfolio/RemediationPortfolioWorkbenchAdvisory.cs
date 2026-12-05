using System.Data.Common;

using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

public sealed record ReviewedPortfolioWorkbenchInput(DateTimeOffset ExpiresAt, string ProposalSha256,
    RemediationPortfolioProposal Proposal, PortfolioUncertainty.Pin Pin, PortfolioUncertainty.Request Request)
{
    // Set only by the authenticated source. Never part of the signed wire input.
    internal string? AttestationDigest { get; init; }
}

public interface IReviewedPortfolioWorkbenchSource
{
    Task<ReviewedPortfolioWorkbenchInput?> ReadAsync(ProjectScopeKey scope, CancellationToken cancellationToken);
}

public sealed record RemediationPortfolioStagedAlternative(string RolloutId, IReadOnlyList<string> StageIds,
    int ActionCount, long WorstCaseServiceSeconds);

public sealed record RemediationPortfolioAdvisory(string Status, RemediationPortfolioStagedAlternative? StagedAlternative,
    IReadOnlyList<string> EvidenceGaps)
{
    public bool AuthorizesExecution => false;
    internal static RemediationPortfolioAdvisory Hold(string reason) => new("insufficient_evidence", null, [reason]);
}

public sealed class RemediationPortfolioWorkbenchAdvisory(IReviewedPortfolioWorkbenchSource source,
    RemediationPortfolioGraphReader reader, TimeProvider clock, OperationalSafetyPolicySettings policies)
{
    public async Task<RemediationPortfolioAdvisory> ReadAsync(ProjectScopeKey scope, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var approved = await source.ReadAsync(scope, ct);
        if (approved is not { Proposal.Binding.Scope: { } snapshot, Pin.Graph.Binding: { } binding,
                AttestationDigest: { Length: 64 } attestation }
            || snapshot.Project != scope || binding != approved.Proposal.Binding || approved.ExpiresAt <= clock.GetUtcNow())
            return RemediationPortfolioAdvisory.Hold("reviewed_capture_missing_or_expired");

        var policyScope = new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        if (!await PoliciesStillMatchAsync(policyScope, approved.Request.Capture?.Services, ct))
            return RemediationPortfolioAdvisory.Hold("reviewed_policy_changed_or_unavailable");

        RemediationPortfolioGraph graph;
        try
        {
            graph = await reader.ReadAsync(snapshot, approved.Proposal, approved.ProposalSha256, ct);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or DbException)
        {
            ct.ThrowIfCancellationRequested();
            return RemediationPortfolioAdvisory.Hold("reviewed_graph_unavailable");
        }

        var result = Evaluate(scope, approved.Pin, graph, approved.Request, clock, ct);
        if (result.StagedAlternative is not null || result.Status != "insufficient_evidence")
        {
            if (!await PoliciesStillMatchAsync(policyScope, approved.Request.Capture?.Services, ct))
                return RemediationPortfolioAdvisory.Hold("reviewed_policy_changed_or_unavailable");
        }

        // Rebind the actual signed bytes and delegated actor, not just the proposal or graph digest.
        var latest = await source.ReadAsync(scope, ct);
        return latest?.AttestationDigest == attestation && approved.ExpiresAt > clock.GetUtcNow()
            ? result : RemediationPortfolioAdvisory.Hold("reviewed_capture_changed_or_withdrawn");
    }

    private async Task<bool> PoliciesStillMatchAsync(OperationalDependencyScope scope,
        IReadOnlyList<PortfolioUncertainty.Service>? services, CancellationToken ct)
    {
        if (services is not { Count: > 0 and <= PortfolioUncertaintyInput.MaxServices })
            return false;

        HashSet<string> checkedIds = new(StringComparer.Ordinal);
        try
        {
            foreach (var service in services)
            {
                ct.ThrowIfCancellationRequested();
                if (service is not { Policy: { UnavailableReason: null } pinned }
                    || !OperationalSafetyPolicyRules.IsValidServiceId(service.Id) || !checkedIds.Add(service.Id)
                    || !OperationalSafetyPolicyRules.Matches(pinned, scope, service.Id))
                    return false;

                var current = await policies.ReadAsync(service.Id, ct);
                if (current.Effective.UnavailableReason is not null || current.Effective.Scope != scope
                    || !string.Equals(current.Effective.Pin, pinned.Pin, StringComparison.Ordinal))
                    return false;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or DbException)
        {
            ct.ThrowIfCancellationRequested();
            return false;
        }

        return true;
    }

    internal static RemediationPortfolioAdvisory Evaluate(ProjectScopeKey scope, PortfolioUncertainty.Pin pin,
        RemediationPortfolioGraph graph, PortfolioUncertainty.Request request, TimeProvider clock, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (pin.Graph.Binding.Scope.Project != scope || graph.Binding.Scope.Project != scope)
            return RemediationPortfolioAdvisory.Hold("reviewed_capture_scope_mismatch");

        // The expected pin comes from the independently signed source. Never mint a pin in the workbench.
        var result = new BoundedRemediationPortfolioOptimizer(clock).OptimizeUnderUncertainty(pin, graph, request, ct);
        ct.ThrowIfCancellationRequested();
        var staged = result.Verdict == PortfolioUncertainty.Verdict.FeasibleWithinModeledBounds
            ? result.Rollouts.Where(r => r.Kind == PortfolioUncertainty.RolloutKind.Staged
                && r.Verdict == PortfolioUncertainty.Verdict.FeasibleWithinModeledBounds)
                .SelectMany(r => r.Alternatives).FirstOrDefault()
            : null;
        var summary = staged is null ? null : new RemediationPortfolioStagedAlternative(
            staged.RolloutId, staged.ScenarioBounds[0].Stages.Select(s => s.StageId).ToArray(),
            staged.Portfolio.Plan.SelectedActionIds.Count, staged.WorstCaseServiceSeconds);
        var gaps = result.Rollouts.SelectMany(r => r.RequiredDiscovery).Select(f => f.Reason)
            .Distinct(StringComparer.Ordinal).Take(8).ToArray();
        return result.Verdict switch
        {
            PortfolioUncertainty.Verdict.FeasibleWithinModeledBounds => new("feasible_within_modeled_bounds", summary, gaps),
            PortfolioUncertainty.Verdict.Infeasible => new("infeasible_within_modeled_bounds", null, gaps),
            PortfolioUncertainty.Verdict.SearchInterrupted => RemediationPortfolioAdvisory.Hold("reviewed_search_interrupted"),
            _ => gaps.Length != 0 ? new("insufficient_evidence", null, gaps)
                : RemediationPortfolioAdvisory.Hold("reviewed_capture_incomplete_or_invalid"),
        };
    }
}
