using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-151 — project stored hops into versioned attacker state transitions without inferring feasibility.</summary>
public static class AttackerSecurityStateTraceProjector
{
    private const string UnresolvedPrincipal = "unresolved";

    public static AttackerSecurityStateTraceResponse Project(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(scope);

        List<SecurityEvidencePathHopRecord> ordered = hops
            .OrderBy(static hop => hop.HopOrdinal)
            .ToList();

        AttackerSecurityStateTraceResponse response = new()
        {
            PathId = path.PathId,
            SnapshotId = path.SnapshotId,
            AuthorizesExecution = false,
        };

        if (ordered.Count == 0)
        {
            response.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.PathHasNoHops);
            return response;
        }

        if (path.PathConfidenceBand != PathConfidenceBand.Confirmed)
        {
            response.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
        }

        SecurityEvidencePathHopRecord first = ordered[0];
        string scopeKey = $"{scope.TenantId:D}/{scope.WorkspaceId:D}/{scope.ProjectId:D}";
        string principal = ResolvePrincipal(first, isEntry: true);

        response.InitialState = new AttackerSecurityStateSnapshot
        {
            NodeId = first.FromNodeId,
            PrincipalId = principal,
            Tick = 0,
            PermitUntilTick = 0,
        };

        if (string.Equals(principal, UnresolvedPrincipal, StringComparison.Ordinal))
        {
            response.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.InitialPrincipalUnresolved);
        }

        int tick = 0;
        string effectivePrincipal = response.InitialState.PrincipalId;

        foreach (SecurityEvidencePathHopRecord hop in ordered)
        {
            tick++;

            string hopPrincipal = ResolvePrincipal(hop, isEntry: false);
            string nextPrincipal = ResolveNextPrincipal(hop, hopPrincipal);

            AttackerSecurityStateTransition transition = new()
            {
                TransitionId = $"hop-{hop.HopOrdinal}",
                FromNodeId = hop.FromNodeId,
                ToNodeId = hop.ToNodeId,
                PrincipalId = hopPrincipal,
                NextPrincipalId = nextPrincipal,
                ScopeKey = scopeKey,
                EvidenceKind = MapEvidenceKind(hop),
                ConditionKind = AttackerSecurityStateTransitionInventoryConditionResolver.ResolveConditionKind(
                    hop,
                    hopPrincipal,
                    nextPrincipal),
                ValidFromTick = tick - 1,
                ValidToTick = tick + 5,
                RequiresPermit = false,
                GrantUntilTick = 0,
                IndividualHopConfidence = hop.HopConfidenceBand.ToString(),
                EvidenceReference = hop.EvidenceReference,
            };

            if (string.Equals(hopPrincipal, UnresolvedPrincipal, StringComparison.Ordinal))
            {
                transition.ProjectionGaps.Add("hop_principal_unresolved");
            }

            if (!string.Equals(nextPrincipal, effectivePrincipal, StringComparison.Ordinal)
                && !hop.EvidenceReference.Contains("role-definition:", StringComparison.OrdinalIgnoreCase))
            {
                transition.ProjectionGaps.Add("identity_change_without_role_evidence");
            }

            response.Transitions.Add(transition);
            effectivePrincipal = nextPrincipal;
        }

        return response;
    }

    private static string ResolvePrincipal(SecurityEvidencePathHopRecord hop, bool isEntry)
    {
        string? rolePrincipal = TryExtractRolePrincipal(hop.EvidenceReference);

        if (!string.IsNullOrWhiteSpace(rolePrincipal))
        {
            return rolePrincipal;
        }

        if (hop.EdgeType.Contains("role", StringComparison.OrdinalIgnoreCase)
            || hop.EdgeType.Contains("identity", StringComparison.OrdinalIgnoreCase))
        {
            return UnresolvedPrincipal;
        }

        return isEntry ? UnresolvedPrincipal : UnresolvedPrincipal;
    }

    private static string ResolveNextPrincipal(SecurityEvidencePathHopRecord hop, string currentPrincipal)
    {
        string? rolePrincipal = TryExtractRolePrincipal(hop.EvidenceReference);

        if (!string.IsNullOrWhiteSpace(rolePrincipal))
        {
            return rolePrincipal;
        }

        return currentPrincipal;
    }

    private static string? TryExtractRolePrincipal(string evidenceReference)
    {
        const string marker = ":role-definition:";

        int index = evidenceReference.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index < 0)
        {
            return null;
        }

        string encoded = evidenceReference[(index + marker.Length)..];
        string decoded = Uri.UnescapeDataString(encoded);

        return string.IsNullOrWhiteSpace(decoded) ? null : decoded.Trim();
    }

    private static string MapEvidenceKind(SecurityEvidencePathHopRecord hop) =>
        hop.HopConfidenceBand switch
        {
            PathConfidenceBand.Confirmed => AttackerSecurityStateEvidenceKind.Known,
            PathConfidenceBand.InsufficientEvidence => AttackerSecurityStateEvidenceKind.Missing,
            _ => AttackerSecurityStateEvidenceKind.Missing,
        };

}