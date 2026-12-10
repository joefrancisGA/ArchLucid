using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ExposureSeverityHonestyProjectorTests
{
    [Fact]
    public void Project_marks_verified_only_when_coverage_complete_and_not_budget_limited()
    {
        ExposureSeverityHonesty honesty = ExposureSeverityHonestyProjector.Project(
            FindingSeverity.Critical,
            FindingSeverity.Critical,
            coverageComplete: true,
            budgetOrSearchLimited: false);

        honesty.ConfidenceBand.Should().Be(ExposureConfidenceBand.Verified);
        honesty.RequiresAuthorizedHumanEscalation.Should().BeFalse();
    }

    [Fact]
    public void Project_escalates_when_critical_plausible_but_unverified_after_budget_exhaustion()
    {
        ExposureSeverityHonesty honesty = ExposureSeverityHonestyProjector.Project(
            verifiedSeverity: null,
            FindingSeverity.Critical,
            coverageComplete: false,
            budgetOrSearchLimited: true,
            deferredWorkSummary: "Remaining mandatory checks not scheduled.");

        honesty.ConfidenceBand.Should().Be(ExposureConfidenceBand.BoundedPlausible);
        honesty.RequiresAuthorizedHumanEscalation.Should().BeTrue();
        honesty.BudgetOrSearchLimited.Should().BeTrue();
    }
}