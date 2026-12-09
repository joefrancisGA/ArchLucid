using ArchLucid.Application.Feasibility;
using ArchLucid.Contracts.Decisioning;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Feasibility;

[Trait("Category", "Unit")]
public sealed class RemediationPrerequisiteFeasibilityEvaluatorTests
{
    [Fact]
    public void Evaluate_returns_feasible_when_all_predicates_satisfied()
    {
        RemediationFeasibilityVerdictDto verdict = RemediationPrerequisiteFeasibilityEvaluator.Evaluate(
            [new RemediationPrerequisitePredicate { PredicateId = "Microsoft.Storage/storageAccounts", RequiredSupport = CustomerEvidenceSupportKind.Supported }],
            [new CustomerCapabilityObservation
            {
                ServiceSku = "Microsoft.Storage/storageAccounts",
                Region = "eastus",
                Support = CustomerEvidenceSupportKind.Supported,
                ObservedAtUtc = "2026-12-01T00:00:00Z",
                EvidenceId = "ev-1",
            }],
            []);

        verdict.Verdict.Should().Be("feasible-within-verified-scope");
    }
}