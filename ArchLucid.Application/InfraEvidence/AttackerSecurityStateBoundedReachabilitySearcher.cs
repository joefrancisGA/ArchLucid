using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — bounded, state-keyed replay of an FND-151 trace with safe reuse detection.</summary>
public static class AttackerSecurityStateBoundedReachabilitySearcher
{
    public static AttackerSecurityStateBoundedReachabilityResponse Search(
        AttackerSecurityStateTraceResponse trace,
        string? goalNodeId = null,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions)
    {
        ArgumentNullException.ThrowIfNull(trace);

        int boundedMaxExpansions = ClampMaxExpansions(maxExpansions);
        string resolvedGoal = ResolveGoalNodeId(trace, goalNodeId);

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

            var feasibility = BuildBudgetLimitedFeasibility(trace, resolvedGoal);
            if (feasibility is not null)
            {
                feasibility.ReasonCode = "coverage";
            }

            response.PathFeasibility = feasibility;
            return response;
        }

        HashSet<AttackerSecurityStateVisitKey> visited = [];
        RegisterVisit(visited, response, trace.InitialState);

        AttackerSecurityStateSnapshot current = Clone(trace.InitialState);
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