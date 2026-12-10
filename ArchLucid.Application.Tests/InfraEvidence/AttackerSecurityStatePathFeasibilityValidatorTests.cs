using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AttackerSecurityStatePathFeasibilityValidatorTests
{
    [Fact]
    public void Validate_incompatible_identity_is_infeasible_with_partial_witness()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStatePathFeasibilityResponse result =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goalNodeId: "done");

        result.AuthorizesExecution.Should().BeFalse();
        result.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Infeasible);
        result.ReasonCode.Should().Be("no-compatible-state");
        result.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
        result.Witness.Should().HaveCount(2);
        result.Witness[0].ViaTransitionId.Should().BeNull();
        result.Witness[1].ViaTransitionId.Should().Be("enter");
    }

    [Fact]
    public void Validate_verified_handoff_is_feasible_with_full_witness()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            initialPermitUntil: 3,
            transitions:
            [
                SymbolicTraceBuilder.Transition("handoff", "start", "station", "role-a", "role-b"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStatePathFeasibilityResponse result =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goalNodeId: "done");

        result.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
        result.ReasonCode.Should().Be("verified-model");
        result.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
        result.Witness.Should().HaveCount(3);
        result.Witness[^1].NodeId.Should().Be("done");
        result.Witness[^1].PrincipalId.Should().Be("role-b");
    }

    [Fact]
    public void Validate_trace_gaps_yield_inconclusive_coverage()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions: [SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a")]);
        trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.InitialPrincipalUnresolved);

        AttackerSecurityStatePathFeasibilityResponse result =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace);

        result.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Inconclusive);
        result.ReasonCode.Should().Be("coverage");
    }

    [Fact]
    public void Validate_incomplete_local_view_trace_gap_is_unknown_coverage()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions: [SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a")]);
        trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);

        AttackerSecurityStatePathFeasibilityResponse result =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace);

        result.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        result.ReasonCode.Should().Be("coverage");
        result.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
    }

    [Fact]
    public void Validate_non_confirmed_hop_confidence_is_unknown_conditional()
    {
        AttackerSecurityStateTransition transition =
            SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a");
        transition.IndividualHopConfidence = "InsufficientEvidence";

        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions: [transition]);

        AttackerSecurityStatePathFeasibilityResponse result =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace);

        result.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        result.ReasonCode.Should().Be("conditional");
    }

    internal static class SymbolicTraceBuilder
    {
        public static AttackerSecurityStateTraceResponse Build(
            string initialPrincipal,
            IReadOnlyList<AttackerSecurityStateTransition> transitions,
            int initialPermitUntil = 0) =>
            new()
            {
                PathId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                SnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                InitialState = new AttackerSecurityStateSnapshot
                {
                    NodeId = "start",
                    PrincipalId = initialPrincipal,
                    Tick = 0,
                    PermitUntilTick = initialPermitUntil,
                },
                Transitions = transitions.ToList(),
            };

        public static AttackerSecurityStateTransition Transition(
            string id,
            string from,
            string to,
            string principal,
            string nextPrincipal) =>
            new()
            {
                TransitionId = id,
                FromNodeId = from,
                ToNodeId = to,
                PrincipalId = principal,
                NextPrincipalId = nextPrincipal,
                ScopeKey = "fixture-scope",
                EvidenceKind = AttackerSecurityStateEvidenceKind.Known,
                ConditionKind = AttackerSecurityStateConditionKind.Met,
                IndividualHopConfidence = "Confirmed",
            };
    }
}