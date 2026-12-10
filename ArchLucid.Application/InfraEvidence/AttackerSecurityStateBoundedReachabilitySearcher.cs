using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — bounded, state-keyed replay of an FND-151 trace with safe reuse detection.</summary>
public static class AttackerSecurityStateBoundedReachabilitySearcher
{
    public static AttackerSecurityStateBoundedReachabilityResponse Search(
        AttackerSecurityStateTraceResponse trace,
        string? goalNodeId = null,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        AttackerSecurityStateBoundedReachabilityIncrementalContext? incrementalContext = null,
        ProjectScopeKey? scopeKey = null)
    {
        ArgumentNullException.ThrowIfNull(trace);

        int boundedMaxExpansions = ClampMaxExpansions(maxExpansions);
        string resolvedGoal = ResolveGoalNodeId(trace, goalNodeId);

        if (incrementalContext is not null)
        {
            string executionDigest =
                AttackerSecurityStateBoundedReachabilityExecutionDigest.Build(trace, resolvedGoal, boundedMaxExpansions);

            if (TryReuseIncrementalExecution(
                    incrementalContext,
                    scopeKey,
                    trace.SnapshotId,
                    trace.PathId,
                    executionDigest,
                    out AttackerSecurityStateBoundedReachabilityResponse? reused))
            {
                return reused;
            }
        }

        AttackerSecurityStateBoundedReachabilityResponse response = new()
        {
            PathId = trace.PathId,
            SnapshotId = trace.SnapshotId,
            GoalNodeId = resolvedGoal,
            MaxExpansions = boundedMaxExpansions,
            AuthorizesExecution = false,
        };

        if (trace.InitialState is null || trace.Transitions.Count == 0)
        {
            response.SearchComplete = false;
            response.IncompleteReasonCode = "coverage";

            AttackerSecurityStatePathFeasibilityResponse? feasibility = BuildBudgetLimitedFeasibility(trace, resolvedGoal);

            if (feasibility is not null)
            {
                feasibility.ReasonCode = "coverage";
            }

            response.PathFeasibility = feasibility;
            return response;
        }

        AttackerSecurityStateSnapshot initialState = trace.InitialState;

        AttackerSecurityStateBoundedReachabilityResponse completed;

        if (trace.AlternateTransitions.Count > 0)
        {
            completed = SearchBranchingGraph(trace, initialState, resolvedGoal, boundedMaxExpansions, response);
        }
        else
        {
            completed = SearchLinearWitness(trace, initialState, resolvedGoal, boundedMaxExpansions, response);
        }

        if (incrementalContext is not null)
        {
            string executionDigest =
                AttackerSecurityStateBoundedReachabilityExecutionDigest.Build(trace, resolvedGoal, boundedMaxExpansions);

            if (scopeKey is not null)
            {
                incrementalContext.RememberExecution(
                    scopeKey,
                    trace.SnapshotId,
                    trace.PathId,
                    executionDigest,
                    completed);
            }
            else
            {
                incrementalContext.LastExecutionDigest = executionDigest;
                incrementalContext.LastResponse = CloneForIncrementalStorage(completed);
            }
        }

        return completed;
    }

    internal static AttackerSecurityStateBoundedReachabilityResponse CloneForIncrementalStorage(
        AttackerSecurityStateBoundedReachabilityResponse source) =>
        CloneForStorage(source);

    private static bool TryReuseIncrementalExecution(
        AttackerSecurityStateBoundedReachabilityIncrementalContext incrementalContext,
        ProjectScopeKey? scopeKey,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse reused)
    {
        if (string.Equals(executionDigest, incrementalContext.LastExecutionDigest, StringComparison.Ordinal)
            && incrementalContext.LastResponse is not null)
        {
            reused = CloneForPriorExecutionReuse(incrementalContext.LastResponse);

            return true;
        }

        if (scopeKey is not null
            && incrementalContext.TryRestoreFromCache(
                scopeKey,
                snapshotId,
                pathId,
                executionDigest,
                out AttackerSecurityStateBoundedReachabilityResponse? cached)
            && cached is not null)
        {
            incrementalContext.LastExecutionDigest = executionDigest;
            incrementalContext.LastResponse = cached;
            reused = CloneForPriorExecutionReuse(cached);

            return true;
        }

        reused = null!;

        return false;
    }

    private static AttackerSecurityStateBoundedReachabilityResponse CloneForPriorExecutionReuse(
        AttackerSecurityStateBoundedReachabilityResponse source)
    {
        AttackerSecurityStateBoundedReachabilityResponse cloned = CloneForStorage(source);
        cloned.PriorExecutionReused = true;

        return cloned;
    }

    private static AttackerSecurityStateBoundedReachabilityResponse CloneForStorage(
        AttackerSecurityStateBoundedReachabilityResponse source) =>
        new()
        {
            PathId = source.PathId,
            SnapshotId = source.SnapshotId,
            GoalNodeId = source.GoalNodeId,
            MaxExpansions = source.MaxExpansions,
            SearchComplete = source.SearchComplete,
            ExpandedStateCount = source.ExpandedStateCount,
            ReusedStateCount = source.ReusedStateCount,
            IncompleteReasonCode = source.IncompleteReasonCode,
            AuthorizesExecution = source.AuthorizesExecution,
            PathFeasibility = source.PathFeasibility is null
                ? null
                : new AttackerSecurityStatePathFeasibilityResponse
                {
                    PathId = source.PathFeasibility.PathId,
                    SnapshotId = source.PathFeasibility.SnapshotId,
                    GoalNodeId = source.PathFeasibility.GoalNodeId,
                    Status = source.PathFeasibility.Status,
                    ReasonCode = source.PathFeasibility.ReasonCode,
                    Gate = source.PathFeasibility.Gate,
                    AuthorizesExecution = source.PathFeasibility.AuthorizesExecution,
                },
        };

    private static AttackerSecurityStateBoundedReachabilityResponse SearchLinearWitness(
        AttackerSecurityStateTraceResponse trace,
        AttackerSecurityStateSnapshot initialState,
        string resolvedGoal,
        int boundedMaxExpansions,
        AttackerSecurityStateBoundedReachabilityResponse response)
    {
        HashSet<AttackerSecurityStateVisitKey> visited = [];
        RegisterVisit(visited, response, initialState);

        AttackerSecurityStateSnapshot current = Clone(initialState);
        int transitionAttempts = 0;

        foreach (AttackerSecurityStateTransition transition in trace.Transitions)
        {
            if (transitionAttempts >= boundedMaxExpansions)
            {
                return MarkBudgetIncomplete(response, trace, resolvedGoal);
            }

            transitionAttempts++;

            AttackerSecurityStateTransitionEvaluation step =
                AttackerSecurityStateTransitionEvaluator.EvaluateSingleTransition(current, transition);

            if (step.StateAfter is null)
            {
                response.SearchComplete = true;
                response.PathFeasibility = AttackerSecurityStatePathFeasibilityValidator.Validate(trace, resolvedGoal);
                return response;
            }

            current = step.StateAfter;
            RegisterVisit(visited, response, current);
        }

        response.SearchComplete = true;
        response.PathFeasibility = AttackerSecurityStatePathFeasibilityValidator.Validate(trace, resolvedGoal);
        return response;
    }

    private static AttackerSecurityStateBoundedReachabilityResponse SearchBranchingGraph(
        AttackerSecurityStateTraceResponse trace,
        AttackerSecurityStateSnapshot initialState,
        string resolvedGoal,
        int boundedMaxExpansions,
        AttackerSecurityStateBoundedReachabilityResponse response)
    {
        Dictionary<(string FromNodeId, string PrincipalId), List<AttackerSecurityStateTransition>> edges =
            IndexReachabilityEdges(trace);

        HashSet<AttackerSecurityStateVisitKey> visited = [];
        RegisterVisit(visited, response, initialState);

        Queue<AttackerSecurityStateSnapshot> queue = new();
        queue.Enqueue(Clone(initialState));

        int transitionAttempts = 0;

        while (queue.Count > 0)
        {
            AttackerSecurityStateSnapshot current = queue.Dequeue();

            if (string.Equals(current.NodeId, resolvedGoal, StringComparison.Ordinal))
            {
                response.SearchComplete = true;
                response.PathFeasibility = AttackerSecurityStatePathFeasibilityValidator.Validate(trace, resolvedGoal);
                return response;
            }

            (string FromNodeId, string PrincipalId) edgeKey = (current.NodeId, current.PrincipalId);

            if (!edges.TryGetValue(edgeKey, out List<AttackerSecurityStateTransition>? outgoing))
            {
                continue;
            }

            foreach (AttackerSecurityStateTransition transition in outgoing)
            {
                if (transitionAttempts >= boundedMaxExpansions)
                {
                    return MarkBudgetIncomplete(response, trace, resolvedGoal);
                }

                transitionAttempts++;

                AttackerSecurityStateTransitionEvaluation step =
                    AttackerSecurityStateTransitionEvaluator.EvaluateSingleTransition(current, transition);

                if (step.StateAfter is null)
                {
                    continue;
                }

                AttackerSecurityStateSnapshot following = step.StateAfter;
                AttackerSecurityStateVisitKey followingKey = ToVisitKey(following);
                bool isNewState = !visited.Contains(followingKey);

                RegisterVisit(visited, response, following);

                if (isNewState)
                {
                    queue.Enqueue(following);
                }
            }
        }

        response.SearchComplete = true;
        response.PathFeasibility = AttackerSecurityStatePathFeasibilityValidator.Validate(trace, resolvedGoal);
        return response;
    }

    private static Dictionary<(string FromNodeId, string PrincipalId), List<AttackerSecurityStateTransition>> IndexReachabilityEdges(
        AttackerSecurityStateTraceResponse trace)
    {
        Dictionary<(string FromNodeId, string PrincipalId), List<AttackerSecurityStateTransition>> indexed = [];

        foreach (AttackerSecurityStateTransition transition in trace.Transitions.Concat(trace.AlternateTransitions)
                     .OrderBy(static transition => transition.TransitionId, StringComparer.Ordinal))
        {
            (string FromNodeId, string PrincipalId) key = (transition.FromNodeId, transition.PrincipalId);

            if (!indexed.TryGetValue(key, out List<AttackerSecurityStateTransition>? bucket))
            {
                bucket = [];
                indexed[key] = bucket;
            }

            bucket.Add(transition);
        }

        return indexed;
    }

    private static void RegisterVisit(
        HashSet<AttackerSecurityStateVisitKey> visited,
        AttackerSecurityStateBoundedReachabilityResponse response,
        AttackerSecurityStateSnapshot snapshot)
    {
        AttackerSecurityStateVisitKey key = ToVisitKey(snapshot);

        if (visited.Add(key))
        {
            response.ExpandedStateCount++;
            return;
        }

        response.ReusedStateCount++;
    }

    private static AttackerSecurityStateBoundedReachabilityResponse MarkBudgetIncomplete(
        AttackerSecurityStateBoundedReachabilityResponse response,
        AttackerSecurityStateTraceResponse trace,
        string resolvedGoal)
    {
        response.SearchComplete = false;
        response.IncompleteReasonCode = "budget";
        response.PathFeasibility = BuildBudgetLimitedFeasibility(trace, resolvedGoal);
        return response;
    }

    private static AttackerSecurityStatePathFeasibilityResponse BuildBudgetLimitedFeasibility(
        AttackerSecurityStateTraceResponse trace,
        string resolvedGoal) =>
        new()
        {
            PathId = trace.PathId,
            SnapshotId = trace.SnapshotId,
            GoalNodeId = resolvedGoal,
            Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown,
            ReasonCode = "budget",
            Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold,
            AuthorizesExecution = false,
        };

    private static int ClampMaxExpansions(int maxExpansions)
    {
        if (maxExpansions < 1)
        {
            return 1;
        }

        if (maxExpansions > AttackerSecurityStateBoundedReachabilityResponse.MaximumMaxExpansions)
        {
            return AttackerSecurityStateBoundedReachabilityResponse.MaximumMaxExpansions;
        }

        return maxExpansions;
    }

    private static string ResolveGoalNodeId(AttackerSecurityStateTraceResponse trace, string? goalNodeId)
    {
        if (!string.IsNullOrWhiteSpace(goalNodeId))
        {
            return goalNodeId.Trim();
        }

        return trace.Transitions.LastOrDefault()?.ToNodeId ?? string.Empty;
    }

    private static AttackerSecurityStateVisitKey ToVisitKey(AttackerSecurityStateSnapshot snapshot) =>
        new(snapshot.NodeId, snapshot.PrincipalId, snapshot.Tick, snapshot.PermitUntilTick);

    private static AttackerSecurityStateSnapshot Clone(AttackerSecurityStateSnapshot snapshot) =>
        new()
        {
            NodeId = snapshot.NodeId,
            PrincipalId = snapshot.PrincipalId,
            Tick = snapshot.Tick,
            PermitUntilTick = snapshot.PermitUntilTick,
        };
}