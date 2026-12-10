using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-155 — map bounded feasibility to evidence-linked reporting authority gates.</summary>
public static class AttackerSecurityStatePathAuthorityGateEvaluator
{
    public static AttackerSecurityStatePathAuthorityResponse Evaluate(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        ProjectScopeKey scope,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? searchCoverageRows = null,
        AttackerSecurityStateBoundedReachabilityIncrementalContext? incrementalContext = null,
        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null,
        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(scope);

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                path,
                hops,
                scope,
                searchCoverageRows,
                snapshotSearchPaths,
                inventoryPrivilegeGraph);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: null,
                maxExpansions,
                incrementalContext,
                scopeKey: scope);

        return Map(reachability);
    }

    public static AttackerSecurityStatePathAuthorityResponse Map(
        AttackerSecurityStateBoundedReachabilityResponse reachability)
    {
        ArgumentNullException.ThrowIfNull(reachability);

        AttackerSecurityStatePathAuthorityResponse response = new()
        {
            AuthorizesExecution = false,
            SearchComplete = reachability.SearchComplete,
        };

        AttackerSecurityStatePathFeasibilityResponse? feasibility = reachability.PathFeasibility;

        if (feasibility is null)
        {
            response.ReportingGate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            response.PathFeasibilityStatus = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;
            response.ReasonCode = reachability.IncompleteReasonCode ?? "coverage";
            response.SuppressAuthoritativeExposureClaims = true;
            return response;
        }

        response.PathFeasibilityStatus = feasibility.Status;
        response.ReasonCode = feasibility.ReasonCode;
        response.ReportingGate = feasibility.Gate;

        bool mayModelSupport = string.Equals(
                feasibility.Status,
                AttackerSecurityStatePathFeasibilityStatusKind.Feasible,
                StringComparison.Ordinal)
            && reachability.SearchComplete
            && string.Equals(
                feasibility.Gate,
                AttackerSecurityStatePathFeasibilityGateKind.ModelSupported,
                StringComparison.Ordinal);

        response.SuppressAuthoritativeExposureClaims = !mayModelSupport;

        if (!mayModelSupport)
        {
            response.ReportingGate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
        }

        return response;
    }
}