using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-152 — deterministic identity continuity and precondition evaluation over an FND-151 trace.</summary>
public static class AttackerSecurityStateTransitionEvaluator
{
    private const string UnresolvedPrincipal = "unresolved";

    public static AttackerSecurityStateTraceEvaluationResponse Evaluate(AttackerSecurityStateTraceResponse trace)
    {
        ArgumentNullException.ThrowIfNull(trace);

        AttackerSecurityStateTraceEvaluationResponse response = new()
        {
            PathId = trace.PathId,
            SnapshotId = trace.SnapshotId,
            AuthorizesExecution = false,
        };

        if (trace.InitialState is null || trace.Transitions.Count == 0)
        {
            response.ChainOutcomeKind = AttackerSecurityStateTransitionOutcomeKind.Unverified;
            response.ChainReasonCode = "trace_incomplete";
            return response;
        }

        AttackerSecurityStateSnapshot current = CloneSnapshot(trace.InitialState);
        string? pathScopeKey = trace.Transitions.Count > 0 ? trace.Transitions[0].ScopeKey : null;

        foreach (AttackerSecurityStateTransition transition in trace.Transitions)
        {
            AttackerSecurityStateTransitionEvaluation evaluation =
                EvaluateSingleTransition(current, transition, pathScopeKey);
            response.TransitionEvaluations.Add(evaluation);

            if (evaluation.StateAfter is not null)
            {
                current = evaluation.StateAfter;
            }

            if (IsTerminalFailure(evaluation.OutcomeKind))
            {
                response.ChainOutcomeKind = evaluation.OutcomeKind;
                response.ChainReasonCode = evaluation.ReasonCode;
                return response;
            }
        }

        AttackerSecurityStateTransitionEvaluation? firstUnverified = response.TransitionEvaluations.FirstOrDefault(evaluation =>
            evaluation.OutcomeKind == AttackerSecurityStateTransitionOutcomeKind.Unverified);

        if (firstUnverified is not null)
        {
            response.ChainOutcomeKind = AttackerSecurityStateTransitionOutcomeKind.Unverified;
            response.ChainReasonCode = firstUnverified.ReasonCode;
            return response;
        }

        response.ChainOutcomeKind = AttackerSecurityStateTransitionOutcomeKind.Supported;
        response.ChainReasonCode = "verified-model";
        return response;
    }

    public static AttackerSecurityStateTransitionEvaluation EvaluateSingleTransition(
        AttackerSecurityStateSnapshot current,
        AttackerSecurityStateTransition transition,
        string? pathScopeKey = null)
    {
        AttackerSecurityStateTransitionEvaluation evaluation = new()
        {
            TransitionId = transition.TransitionId,
            StateBefore = CloneSnapshot(current),
        };

        if (!string.IsNullOrWhiteSpace(pathScopeKey)
            && !string.Equals(transition.ScopeKey, pathScopeKey, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "transition_scope_mismatch");
        }

        if (!string.Equals(transition.FromNodeId, current.NodeId, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "from_node_mismatch");
        }

        if (HasExplicitValidityWindow(transition)
            && (current.Tick < transition.ValidFromTick || current.Tick >= transition.ValidToTick))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "transition_outside_validity_window");
        }

        if (string.Equals(transition.EvidenceKind, AttackerSecurityStateEvidenceKind.Denied, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "evidence_denied");
        }

        if (string.Equals(transition.ConditionKind, AttackerSecurityStateConditionKind.NotMet, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "condition_not_met");
        }

        if (string.Equals(transition.EvidenceKind, AttackerSecurityStateEvidenceKind.Missing, StringComparison.Ordinal)
            || string.Equals(transition.ConditionKind, AttackerSecurityStateConditionKind.Unknown, StringComparison.Ordinal)
            || string.Equals(transition.PrincipalId, UnresolvedPrincipal, StringComparison.Ordinal)
            || string.Equals(transition.NextPrincipalId, UnresolvedPrincipal, StringComparison.Ordinal))
        {
            evaluation.EvaluationGaps.Add("insufficient_transition_evidence");
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Unverified, "transition_unverified");
        }

        if (!string.Equals(transition.PrincipalId, current.PrincipalId, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "identity_actor_mismatch");
        }

        bool identityHandoff = !string.Equals(transition.PrincipalId, transition.NextPrincipalId, StringComparison.Ordinal);

        if (identityHandoff
            && !string.Equals(transition.EvidenceKind, AttackerSecurityStateEvidenceKind.Known, StringComparison.Ordinal))
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "identity_handoff_unsubstantiated");
        }

        foreach (string gap in transition.ProjectionGaps)
        {
            evaluation.EvaluationGaps.Add(gap);
        }

        if (transition.ProjectionGaps.Count > 0)
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Unverified, "projection_gap_blocks_support");
        }

        int arrivalTick = current.Tick + 1;
        int permitUntil = current.PermitUntilTick;

        if (identityHandoff)
        {
            // Permits bind to the prior principal; they do not transfer across an evidenced handoff.
            permitUntil = Math.Max(transition.GrantUntilTick, 0);
        }
        else if (transition.GrantUntilTick > permitUntil)
        {
            permitUntil = transition.GrantUntilTick;
        }

        if (transition.RequiresPermit && arrivalTick > permitUntil)
        {
            return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Contradicted, "required_permit_expired");
        }

        evaluation.StateAfter = new AttackerSecurityStateSnapshot
        {
            NodeId = transition.ToNodeId,
            PrincipalId = transition.NextPrincipalId,
            Tick = arrivalTick,
            PermitUntilTick = permitUntil,
        };

        return Finish(evaluation, AttackerSecurityStateTransitionOutcomeKind.Supported, "transition_supported");
    }

    private static AttackerSecurityStateTransitionEvaluation Finish(
        AttackerSecurityStateTransitionEvaluation evaluation,
        string outcomeKind,
        string reasonCode)
    {
        evaluation.OutcomeKind = outcomeKind;
        evaluation.ReasonCode = reasonCode;
        return evaluation;
    }

    private static bool IsTerminalFailure(string outcomeKind) =>
        string.Equals(outcomeKind, AttackerSecurityStateTransitionOutcomeKind.Contradicted, StringComparison.Ordinal)
        || string.Equals(outcomeKind, AttackerSecurityStateTransitionOutcomeKind.Unsupported, StringComparison.Ordinal);

    private static bool HasExplicitValidityWindow(AttackerSecurityStateTransition transition) =>
        transition.ValidToTick > transition.ValidFromTick;

    private static AttackerSecurityStateSnapshot CloneSnapshot(AttackerSecurityStateSnapshot snapshot) =>
        new()
        {
            NodeId = snapshot.NodeId,
            PrincipalId = snapshot.PrincipalId,
            Tick = snapshot.Tick,
            PermitUntilTick = snapshot.PermitUntilTick,
        };
}