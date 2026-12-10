using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — canonical digest of bounded reachability inputs (incremental reuse, TB-2411-adjacent).</summary>
public static class AttackerSecurityStateBoundedReachabilityExecutionDigest
{
    private static readonly JsonSerializerOptions CanonicalOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Build(
        AttackerSecurityStateTraceResponse trace,
        string goalNodeId,
        int maxExpansions)
    {
        ArgumentNullException.ThrowIfNull(trace);

        object payload = new
        {
            pathId = trace.PathId,
            snapshotId = trace.SnapshotId,
            goalNodeId,
            maxExpansions,
            initial = trace.InitialState is null
                ? null
                : new
                {
                    nodeId = trace.InitialState.NodeId,
                    principalId = trace.InitialState.PrincipalId,
                    tick = trace.InitialState.Tick,
                    permitUntilTick = trace.InitialState.PermitUntilTick,
                },
            traceGaps = trace.TraceGaps.OrderBy(static gap => gap, StringComparer.Ordinal).ToList(),
            transitions = trace.Transitions
                .OrderBy(static transition => transition.TransitionId, StringComparer.Ordinal)
                .Select(ToCanonicalTransition)
                .ToList(),
            alternateTransitions = trace.AlternateTransitions
                .OrderBy(static transition => transition.TransitionId, StringComparer.Ordinal)
                .Select(ToCanonicalTransition)
                .ToList(),
        };

        string canonical = JsonSerializer.Serialize(payload, CanonicalOptions);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static object ToCanonicalTransition(AttackerSecurityStateTransition transition) =>
        new
        {
            transitionId = transition.TransitionId,
            fromNodeId = transition.FromNodeId,
            toNodeId = transition.ToNodeId,
            principalId = transition.PrincipalId,
            nextPrincipalId = transition.NextPrincipalId,
            scopeKey = transition.ScopeKey,
            evidenceKind = transition.EvidenceKind,
            conditionKind = transition.ConditionKind,
            requiresPermit = transition.RequiresPermit,
            grantUntilTick = transition.GrantUntilTick,
            validFromTick = transition.ValidFromTick,
            validToTick = transition.ValidToTick,
        };
}