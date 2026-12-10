using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using static ArchLucid.Application.Tests.InfraEvidence.AttackerSecurityStatePathFeasibilityValidatorTests;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AttackerSecurityStateBoundedReachabilitySearcherTests
{
    [Fact]
    public void Search_with_sufficient_budget_completes_and_matches_feasibility()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition(
                    "handoff",
                    "start",
                    "station",
                    "role-a",
                    "role-b"),
                SymbolicTraceBuilder.Transition(
                    "finish",
                    "station",
                    "done",
                    "role-b",
                    "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse result =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 8);

        result.SearchComplete.Should().BeTrue();
        result.ExpandedStateCount.Should().Be(3);
        result.ReusedStateCount.Should().Be(0);
        result.PathFeasibility!.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
    }

    [Fact]
    public void Search_with_exhausted_budget_is_incomplete_and_withholds_feasibility_claim()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition(
                    "handoff",
                    "start",
                    "station",
                    "role-a",
                    "role-b"),
                SymbolicTraceBuilder.Transition(
                    "finish",
                    "station",
                    "done",
                    "role-b",
                    "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse result =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 1);

        result.SearchComplete.Should().BeFalse();
        result.IncompleteReasonCode.Should().Be("budget");
        result.PathFeasibility!.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        result.PathFeasibility!.ReasonCode.Should().Be("budget");
        result.AuthorizesExecution.Should().BeFalse();
    }

    [Fact]
    public void Search_clamps_max_expansions_to_supported_bounds()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse result =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, maxExpansions: 9999);

        result.MaxExpansions.Should().Be(AttackerSecurityStateBoundedReachabilityResponse.MaximumMaxExpansions);
    }

    [Fact]
    public void Search_stops_on_contradicted_transition_without_exceeding_budget()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse result =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 8);

        result.SearchComplete.Should().BeTrue();
        result.ExpandedStateCount.Should().Be(2);
        result.PathFeasibility!.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Infeasible);
        result.PathFeasibility!.ReasonCode.Should().Be("no-compatible-state");
    }

    [Fact]
    public void Search_branching_graph_counts_state_reuse_when_parallel_edges_reach_same_snapshot()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("witness", "start", "station", "role-a", "role-a"),
            ]);

        trace.AlternateTransitions.Add(
            SymbolicTraceBuilder.Transition("parallel", "start", "station", "role-a", "role-a"));

        AttackerSecurityStateBoundedReachabilityResponse result =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "station", maxExpansions: 8);

        result.SearchComplete.Should().BeTrue();
        result.ReusedStateCount.Should().BeGreaterThan(0);
        result.ExpandedStateCount.Should().Be(2);
    }

    [Fact]
    public void Search_incremental_context_reuses_prior_execution_when_inputs_unchanged()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-a", "role-a"),
            ]);

        AttackerSecurityStateBoundedReachabilityIncrementalContext incrementalContext = new();

        AttackerSecurityStateBoundedReachabilityResponse first =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: "done",
                maxExpansions: 8,
                incrementalContext);

        AttackerSecurityStateBoundedReachabilityResponse second =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: "done",
                maxExpansions: 8,
                incrementalContext);

        first.PriorExecutionReused.Should().BeFalse();
        second.PriorExecutionReused.Should().BeTrue();
        second.PathFeasibility!.Status.Should().Be(first.PathFeasibility!.Status);
        second.PathFeasibility!.ReasonCode.Should().Be(first.PathFeasibility!.ReasonCode);
    }
}