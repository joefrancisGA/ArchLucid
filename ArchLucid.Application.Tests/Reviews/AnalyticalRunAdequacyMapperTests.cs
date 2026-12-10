using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Reviews;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Reviews;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AnalyticalRunAdequacyMapperTests
{
    [Fact]
    public void FromReceipt_never_allows_definitive_conclusion_for_approximate_or_incomplete_runs()
    {
        ReviewWorkReceipt approximate = new(
            "input-v1",
            "rules-v1",
            ReviewWorkMode.Approximate,
            new(4, 20),
            new(2, 10),
            ReviewWorkStop.Completed,
            allRequiredEvidenceVerified: true);
        AnalyticalRunAdequacy mapped = AnalyticalRunAdequacyMapper.FromReceipt(approximate);

        mapped.MaySupportDefinitiveSecurityConclusion.Should().BeFalse();
        mapped.Mode.Should().Be(AnalyticalEvaluationMode.Approximate);
    }

    [Fact]
    public void FromReceipt_allows_definitive_conclusion_only_for_exact_completed_verified_runs()
    {
        ReviewWorkReceipt exact = new(
            "input-v1",
            "rules-v1",
            ReviewWorkMode.Exact,
            new(4, 20),
            new(2, 10),
            ReviewWorkStop.Completed,
            allRequiredEvidenceVerified: true);

        AnalyticalRunAdequacy mapped = AnalyticalRunAdequacyMapper.FromReceipt(exact);

        mapped.MaySupportDefinitiveSecurityConclusion.Should().BeTrue();
        mapped.Stop.Should().Be(AnalyticalStoppingOutcome.Completed);
    }
}