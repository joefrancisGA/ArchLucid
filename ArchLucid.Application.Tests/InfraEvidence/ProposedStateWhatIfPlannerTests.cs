using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class ProposedStateWhatIfPlannerTests
{
    [Fact]
    public void ComparePathCounts_includes_non_applied_disclaimer()
    {
        ProposedStateWhatIfResult result = ProposedStateWhatIfPlanner.ComparePathCounts(
            observedSecureNowPathCount: 5,
            proposedSecureNowPathCount: 3,
            changedPremise: "Remove shared NAT hop in proposal");

        result.NonAppliedDisclaimer.Should().Be(ProposedStateWhatIfResult.DefaultNonAppliedDisclaimer);
        result.Deltas.Should().ContainSingle();
        result.Deltas[0].ProposedPathCount.Should().Be(3);
    }

    [Fact]
    public void CompareOperational_surfaces_counterfactual_unsafe_transition()
    {
        OperationalDependencyNode[] baselineNodes =
        [
            new("checkout", OperationalAvailability.Available, true, [["path-a", "path-b"]]),
            new("path-a", OperationalAvailability.Available, false, []),
            new("path-b", OperationalAvailability.Available, false, []),
        ];
        OperationalDependencyNode[] proposedNodes =
        [
            new("checkout", OperationalAvailability.Available, true, [["only-path"]]),
            new("only-path", OperationalAvailability.Unavailable, false, []),
        ];

        ProposedStateWhatIfResult result = ProposedStateWhatIfPlanner.CompareOperational(
            new OperationalScenario(baselineNodes, [], TopologyComplete: true),
            new OperationalScenario(proposedNodes, [], TopologyComplete: true),
            new OperationalSafetyPolicy(["checkout"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true),
            "Consolidate to a single unavailable path");

        result.Operational.Should().NotBeNull();
        result.Operational!.IntroducedUnsafeOperationalDecision.Should().BeTrue();
        result.Operational.ProposedSafetyDecision.Should().Be(nameof(OperationalSafety.Unsafe));
    }

    [Fact]
    public void CompareSecurityPosture_composes_path_operational_and_privilege_slices()
    {
        CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant[] baseline =
        [
            new("principal-a", "checkout"),
            new("principal-b", "shipping"),
        ];
        CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant[] proposed =
        [
            new("principal-a", "checkout"),
            new("principal-a", "shipping"),
        ];

        ProposedStateWhatIfResult result = ProposedStateWhatIfPlanner.CompareSecurityPosture(
            observedSecureNowPathCount: 4,
            proposedSecureNowPathCount: 2,
            operationalBaseline: new OperationalScenario([
                new("checkout", OperationalAvailability.Available, true, [["path-a", "path-b"]]),
                new("path-a", OperationalAvailability.Available, false, []),
                new("path-b", OperationalAvailability.Available, false, []),
            ], [], TopologyComplete: true),
            operationalProposed: new OperationalScenario([
                new("checkout", OperationalAvailability.Available, true, [["only"]]),
                new("only", OperationalAvailability.Unavailable, false, []),
            ], [], TopologyComplete: true),
            operationalPolicy: new OperationalSafetyPolicy(["checkout"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true),
            privilegeBaseline: baseline,
            privilegeProposed: proposed,
            changedPremise: "Shared identity and path consolidation");

        result.Deltas.Should().ContainSingle();
        result.Operational.Should().NotBeNull();
        result.Privilege.Should().NotBeNull();
        result.Privilege!.IntroducedConcentratedPrincipals.Should().ContainSingle().Which.Should().Be("principal-a");
    }
}