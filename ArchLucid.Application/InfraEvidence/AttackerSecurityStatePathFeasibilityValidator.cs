using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-153 — compose FND-152 transition evaluation into whole-path feasibility and witness.</summary>
public static class AttackerSecurityStatePathFeasibilityValidator
{
    public static AttackerSecurityStatePathFeasibilityResponse Validate(
        AttackerSecurityStateTraceResponse trace,
        string? goalNodeId = null)
    {
        ArgumentNullException.ThrowIfNull(trace);

        string resolvedGoal = ResolveGoalNodeId(trace, goalNodeId);

        AttackerSecurityStatePathFeasibilityResponse response = new()
        {
            PathId = trace.PathId,
            SnapshotId = trace.SnapshotId,
            GoalNodeId = resolvedGoal,
            AuthorizesExecution = false,
        };

        if (trace.TraceGaps.Count > 0)
        {
            response.ReasonCode = "coverage";
            response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            response.Status = trace.TraceGaps.All(static gap =>
                    string.Equals(gap, AttackerSecurityStateTraceGapCodes.IncompleteLocalView, StringComparison.Ordinal))
                ? AttackerSecurityStatePathFeasibilityStatusKind.Unknown
                : AttackerSecurityStatePathFeasibilityStatusKind.Inconclusive;
            return response;
        }

        if (HasNonConfirmedHopConfidence(trace))
        {
            response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;
            response.ReasonCode = "conditional";
            response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            return response;
        }

        AttackerSecurityStateTraceEvaluationResponse evaluation = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);
        AppendWitnessPrefix(response, trace.InitialState, viaTransitionId: null);

        foreach (AttackerSecurityStateTransitionEvaluation transitionEvaluation in evaluation.TransitionEvaluations)
        {
            if (transitionEvaluation.OutcomeKind == AttackerSecurityStateTransitionOutcomeKind.Supported
                && transitionEvaluation.StateAfter is not null)
            {
                AppendWitnessStep(response, transitionEvaluation.StateAfter, transitionEvaluation.TransitionId);
                continue;
            }

            if (transitionEvaluation.OutcomeKind == AttackerSecurityStateTransitionOutcomeKind.Contradicted)
            {
                response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Infeasible;
                response.ReasonCode = MapInfeasibleReason(transitionEvaluation.ReasonCode);
                response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
                return response;
            }

            response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;
            response.ReasonCode = MapUnknownReason(transitionEvaluation.ReasonCode);
            response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            return response;
        }

        if (!string.Equals(evaluation.ChainOutcomeKind, AttackerSecurityStateTransitionOutcomeKind.Supported, StringComparison.Ordinal))
        {
            response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;
            response.ReasonCode = MapUnknownReason(evaluation.ChainReasonCode);
            response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            return response;
        }

        AttackerSecurityStatePathWitnessStep? terminal = response.Witness.LastOrDefault();

        if (terminal is null || !string.Equals(terminal.NodeId, resolvedGoal, StringComparison.Ordinal))
        {
            response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Infeasible;
            response.ReasonCode = "no-compatible-state";
            response.Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold;
            return response;
        }

        response.Status = AttackerSecurityStatePathFeasibilityStatusKind.Feasible;
        response.ReasonCode = "verified-model";
        response.Gate = AttackerSecurityStatePathFeasibilityGateKind.ModelSupported;
        return response;
    }

    private static string ResolveGoalNodeId(AttackerSecurityStateTraceResponse trace, string? goalNodeId)
    {
        if (!string.IsNullOrWhiteSpace(goalNodeId))
        {
            return goalNodeId.Trim();
        }

        AttackerSecurityStateTransition? last = trace.Transitions.LastOrDefault();

        return last?.ToNodeId ?? string.Empty;
    }

    private static bool HasNonConfirmedHopConfidence(AttackerSecurityStateTraceResponse trace) =>
        trace.Transitions.Any(transition =>
            !string.Equals(transition.IndividualHopConfidence, "Confirmed", StringComparison.OrdinalIgnoreCase));

    private static string MapInfeasibleReason(string transitionReason) =>
        transitionReason switch
        {
            "identity_actor_mismatch" => "no-compatible-state",
            "required_permit_expired" => "no-compatible-state",
            "from_node_mismatch" => "no-compatible-state",
            "evidence_denied" => "no-compatible-state",
            "condition_not_met" => "no-compatible-state",
            "transition_outside_validity_window" => "no-compatible-state",
            "transition_scope_mismatch" => "no-compatible-state",
            _ => "no-compatible-state",
        };

    private static string MapUnknownReason(string transitionReason) =>
        transitionReason switch
        {
            "projection_gap_blocks_support" => "conditional",
            "transition_unverified" => "conditional",
            "trace_incomplete" => "coverage",
            _ => "conditional",
        };

    private static void AppendWitnessPrefix(
        AttackerSecurityStatePathFeasibilityResponse response,
        AttackerSecurityStateSnapshot? initialState,
        string? viaTransitionId)
    {
        if (initialState is null)
        {
            return;
        }

        AppendWitnessStep(response, initialState, viaTransitionId);
    }

    private static void AppendWitnessStep(
        AttackerSecurityStatePathFeasibilityResponse response,
        AttackerSecurityStateSnapshot snapshot,
        string? viaTransitionId)
    {
        response.Witness.Add(new AttackerSecurityStatePathWitnessStep
        {
            ViaTransitionId = viaTransitionId,
            NodeId = snapshot.NodeId,
            PrincipalId = snapshot.PrincipalId,
            Tick = snapshot.Tick,
            PermitUntilTick = snapshot.PermitUntilTick,
        });
    }
}