using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

using static ArchLucid.Application.Tests.InfraEvidence.AttackerSecurityStatePathFeasibilityValidatorTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AttackerSecurityStatePathAuthorityGateEvaluatorTests
{
    [Fact]
    public void Map_feasible_complete_search_allows_model_supported_reporting_only()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("handoff", "start", "station", "role-a", "role-b"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 8);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.AuthorizesExecution.Should().BeFalse();
        authority.SearchComplete.Should().BeTrue();
        authority.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
        authority.SuppressAuthoritativeExposureClaims.Should().BeFalse();
        authority.PathFeasibilityStatus.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
    }

    [Fact]
    public void Map_infeasible_chain_suppresses_authoritative_exposure_claims()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 8);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
        authority.SuppressAuthoritativeExposureClaims.Should().BeTrue();
        authority.PathFeasibilityStatus.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Infeasible);
    }

    [Fact]
    public void Map_budget_incomplete_withholds_reporting_authority()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("handoff", "start", "station", "role-a", "role-b"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-b", "role-b"),
            ]);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: "done", maxExpansions: 1);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.SearchComplete.Should().BeFalse();
        authority.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
        authority.SuppressAuthoritativeExposureClaims.Should().BeTrue();
        authority.ReasonCode.Should().Be("budget");
    }
}