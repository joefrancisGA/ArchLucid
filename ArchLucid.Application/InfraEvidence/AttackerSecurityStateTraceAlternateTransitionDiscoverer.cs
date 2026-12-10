using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — reachability-only alternate edges from sibling paths in the same snapshot search graph.</summary>
public static class AttackerSecurityStateTraceAlternateTransitionDiscoverer
{
    public const int MaxAlternateTransitions = 16;

    public const int MaxSiblingPathsToEvaluate = 64;

    public static void ApplyFromSnapshotSearchGraph(
        AttackerSecurityStateTraceResponse witnessTrace,
        Guid witnessPathId,
        ProjectScopeKey scope,
        IReadOnlyList<SecurityEvidencePathWithHops> snapshotPaths)
    {
        ArgumentNullException.ThrowIfNull(witnessTrace);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(snapshotPaths);

        if (snapshotPaths.Count <= 1 || witnessTrace.Transitions.Count == 0)
        {
            return;
        }

        HashSet<string> existingKeys = BuildReachabilityKeys(witnessTrace);
        int siblingsConsidered = 0;

        foreach (SecurityEvidencePathWithHops sibling in snapshotPaths)
        {
            if (siblingsConsidered >= MaxSiblingPathsToEvaluate)
            {
                break;
            }

            if (sibling.Path.PathId == witnessPathId || sibling.Hops.Count == 0)
            {
                continue;
            }

            siblingsConsidered++;

            AttackerSecurityStateTraceResponse siblingTrace =
                AttackerSecurityStateTraceProjector.Project(sibling.Path, sibling.Hops, scope);

            if (siblingTrace.Transitions.Count == 0)
            {
                continue;
            }

            int sharedPrefixLength = CountSharedPrefixLength(witnessTrace.Transitions, siblingTrace.Transitions);

            if (sharedPrefixLength >= siblingTrace.Transitions.Count)
            {
                continue;
            }

            AttackerSecurityStateTransition diverging = siblingTrace.Transitions[sharedPrefixLength];

            if (sharedPrefixLength < witnessTrace.Transitions.Count
                && TransitionsMatch(witnessTrace.Transitions[sharedPrefixLength], diverging))
            {
                continue;
            }

            if (!TryAddReachabilityAlternate(
                    witnessTrace,
                    diverging,
                    $"alt-{sibling.Path.PathId:N}-{diverging.TransitionId}",
                    existingKeys))
            {
                return;
            }
        }
    }

    internal static HashSet<string> BuildReachabilityKeys(AttackerSecurityStateTraceResponse witnessTrace)
    {
        HashSet<string> keys = BuildTransitionKeys(witnessTrace.Transitions);

        foreach (AttackerSecurityStateTransition alternate in witnessTrace.AlternateTransitions)
        {
            keys.Add(ReachabilityKey(alternate));
        }

        return keys;
    }

    internal static bool TryAddReachabilityAlternate(
        AttackerSecurityStateTraceResponse witnessTrace,
        AttackerSecurityStateTransition source,
        string transitionId,
        HashSet<string> existingKeys)
    {
        if (witnessTrace.AlternateTransitions.Count >= MaxAlternateTransitions)
        {
            return false;
        }

        string key = ReachabilityKey(source);

        if (!existingKeys.Add(key))
        {
            return true;
        }

        AttackerSecurityStateTransition alternate = CloneWithTransitionId(source, transitionId);
        witnessTrace.AlternateTransitions.Add(alternate);

        return true;
    }

    internal static AttackerSecurityStateTransition CloneWithTransitionId(
        AttackerSecurityStateTransition source,
        string transitionId) =>
        new()
        {
            TransitionId = transitionId,
            FromNodeId = source.FromNodeId,
            ToNodeId = source.ToNodeId,
            PrincipalId = source.PrincipalId,
            NextPrincipalId = source.NextPrincipalId,
            ScopeKey = source.ScopeKey,
            EvidenceKind = source.EvidenceKind,
            ConditionKind = source.ConditionKind,
            RequiresPermit = source.RequiresPermit,
            GrantUntilTick = source.GrantUntilTick,
            ValidFromTick = source.ValidFromTick,
            ValidToTick = source.ValidToTick,
            IndividualHopConfidence = source.IndividualHopConfidence,
            EvidenceReference = source.EvidenceReference,
        };

    private static HashSet<string> BuildTransitionKeys(IReadOnlyList<AttackerSecurityStateTransition> transitions)
    {
        HashSet<string> keys = new(StringComparer.Ordinal);

        foreach (AttackerSecurityStateTransition transition in transitions)
        {
            keys.Add(ReachabilityKey(transition));
        }

        return keys;
    }

    internal static string ReachabilityKeyFor(AttackerSecurityStateTransition transition) =>
        ReachabilityKey(transition);

    private static string ReachabilityKey(AttackerSecurityStateTransition transition) =>
        string.Join(
            '\u001f',
            transition.FromNodeId,
            transition.ToNodeId,
            transition.PrincipalId,
            transition.NextPrincipalId,
            transition.ConditionKind);

    private static int CountSharedPrefixLength(
        IReadOnlyList<AttackerSecurityStateTransition> witness,
        IReadOnlyList<AttackerSecurityStateTransition> sibling)
    {
        int limit = Math.Min(witness.Count, sibling.Count);
        int shared = 0;

        for (int index = 0; index < limit; index++)
        {
            if (!TransitionsMatch(witness[index], sibling[index]))
            {
                break;
            }

            shared++;
        }

        return shared;
    }

    private static bool TransitionsMatch(
        AttackerSecurityStateTransition left,
        AttackerSecurityStateTransition right) =>
        string.Equals(left.FromNodeId, right.FromNodeId, StringComparison.OrdinalIgnoreCase)
        && string.Equals(left.ToNodeId, right.ToNodeId, StringComparison.OrdinalIgnoreCase)
        && string.Equals(left.PrincipalId, right.PrincipalId, StringComparison.Ordinal)
        && string.Equals(left.NextPrincipalId, right.NextPrincipalId, StringComparison.Ordinal)
        && string.Equals(left.ConditionKind, right.ConditionKind, StringComparison.Ordinal);
}