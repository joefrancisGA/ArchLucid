using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AttackerSecurityStateTransitionEvaluatorTests
{
    [Fact]
    public void Evaluate_incompatible_identity_chain_contradicts_on_actor_mismatch()
    {
        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            transitions:
            [
                BuildTransition("enter", "start", "station", "role-a", "role-a", known: true),
                BuildTransition("finish", "station", "done", "role-b", "role-b", known: true),
            ]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.AuthorizesExecution.Should().BeFalse();
        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Contradicted);
        result.ChainReasonCode.Should().Be("identity_actor_mismatch");
        result.TransitionEvaluations.Should().HaveCount(2);
        result.TransitionEvaluations[0].OutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Supported);
        result.TransitionEvaluations[1].OutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Contradicted);
    }

    [Fact]
    public void Evaluate_verified_handoff_chain_is_supported_without_authorizing_execution()
    {
        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            initialPermitUntil: 3,
            transitions:
            [
                BuildTransition("handoff", "start", "station", "role-a", "role-b", known: true),
                BuildTransition("finish", "station", "done", "role-b", "role-b", known: true),
            ]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.AuthorizesExecution.Should().BeFalse();
        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Supported);
        result.ChainReasonCode.Should().Be("verified-model");
        result.TransitionEvaluations[^1].StateAfter!.PrincipalId.Should().Be("role-b");
        result.TransitionEvaluations[^1].StateAfter!.NodeId.Should().Be("done");
    }

    [Fact]
    public void Evaluate_permit_does_not_transfer_across_handoff_when_grant_absent()
    {
        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            initialPermitUntil: 3,
            transitions:
            [
                BuildTransition("handoff", "start", "station", "role-a", "role-b", known: true, requiresPermit: true),
            ]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Contradicted);
        result.ChainReasonCode.Should().Be("required_permit_expired");
    }

    [Fact]
    public void Evaluate_transition_outside_validity_window_contradicts()
    {
        AttackerSecurityStateTransition transition = BuildTransition(
            "finish",
            "station",
            "done",
            "role-a",
            "role-a",
            known: true);
        transition.ValidFromTick = 0;
        transition.ValidToTick = 1;

        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            transitions:
            [
                BuildTransition("enter", "start", "station", "role-a", "role-a", known: true),
                transition,
            ]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Contradicted);
        result.ChainReasonCode.Should().Be("transition_outside_validity_window");
    }

    [Fact]
    public void Evaluate_transition_scope_mismatch_contradicts_against_path_scope()
    {
        AttackerSecurityStateTransition first = BuildTransition(
            "enter",
            "start",
            "station",
            "role-a",
            "role-a",
            known: true);
        first.ScopeKey = "reviewed-fixture";

        AttackerSecurityStateTransition second = BuildTransition(
            "finish",
            "station",
            "done",
            "role-a",
            "role-a",
            known: true);
        second.ScopeKey = "unrelated-fixture";

        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            transitions: [first, second]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Contradicted);
        result.ChainReasonCode.Should().Be("transition_scope_mismatch");
    }

    [Fact]
    public void Evaluate_projection_gap_marks_transition_unverified()
    {
        AttackerSecurityStateTransition transition = BuildTransition(
            "hop",
            "start",
            "station",
            "role-a",
            "role-a",
            known: true);
        transition.ProjectionGaps.Add("identity_change_without_role_evidence");

        AttackerSecurityStateTraceResponse trace = BuildSymbolicTrace(
            initialPrincipal: "role-a",
            transitions: [transition]);

        AttackerSecurityStateTraceEvaluationResponse result = AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        result.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Unverified);
        result.ChainReasonCode.Should().Be("projection_gap_blocks_support");
    }

    private static AttackerSecurityStateTraceResponse BuildSymbolicTrace(
        string initialPrincipal,
        IReadOnlyList<AttackerSecurityStateTransition> transitions,
        int initialPermitUntil = 0)
    {
        return new AttackerSecurityStateTraceResponse
        {
            PathId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            SnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            AuthorizesExecution = false,
            InitialState = new AttackerSecurityStateSnapshot
            {
                NodeId = "start",
                PrincipalId = initialPrincipal,
                Tick = 0,
                PermitUntilTick = initialPermitUntil,
            },
            Transitions = transitions.ToList(),
        };
    }

    private static AttackerSecurityStateTransition BuildTransition(
        string id,
        string from,
        string to,
        string principal,
        string nextPrincipal,
        bool known,
        bool requiresPermit = false)
    {
        return new AttackerSecurityStateTransition
        {
            TransitionId = id,
            FromNodeId = from,
            ToNodeId = to,
            PrincipalId = principal,
            NextPrincipalId = nextPrincipal,
            ScopeKey = "fixture-scope",
            EvidenceKind = known ? AttackerSecurityStateEvidenceKind.Known : AttackerSecurityStateEvidenceKind.Missing,
            ConditionKind = AttackerSecurityStateConditionKind.Met,
            IndividualHopConfidence = "Confirmed",
            RequiresPermit = requiresPermit,
        };
    }
}