using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class EngineVerificationConfirmedRateAggregationTests
{
    [Fact]
    public void BuildRows_returns_null_rate_when_verifiable_denominator_below_min_sample()
    {
        List<EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef> results = [];

        for (int index = 0; index < 19; index++)
        {
            results.Add(new EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef(
                "security-baseline",
                FindingVerificationStatus.Materialized));
        }

        IReadOnlyList<EngineVerificationConfirmedRateRow> rows =
            EngineVerificationConfirmedRateAggregation.BuildRows(results, minSample: 20);

        rows.Should().ContainSingle();
        rows[0].VerifiableDenominator.Should().Be(19);
        rows[0].ConfirmedRate.Should().BeNull();
    }

    [Fact]
    public void BuildRows_computes_confirmed_rate_at_min_sample_excluding_not_verifiable()
    {
        List<EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef> results =
        [
            ..Enumerable.Repeat(
                new EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef(
                    "security-baseline",
                    FindingVerificationStatus.Materialized),
                10),
            ..Enumerable.Repeat(
                new EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef(
                    "security-baseline",
                    FindingVerificationStatus.Mitigated),
                5),
            ..Enumerable.Repeat(
                new EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef(
                    "security-baseline",
                    FindingVerificationStatus.NotObserved),
                5),
            ..Enumerable.Repeat(
                new EngineVerificationConfirmedRateAggregation.EngineVerificationResultEngineRef(
                    "security-baseline",
                    FindingVerificationStatus.NotVerifiable),
                5),
        ];

        IReadOnlyList<EngineVerificationConfirmedRateRow> rows =
            EngineVerificationConfirmedRateAggregation.BuildRows(results, minSample: 20);

        rows.Should().ContainSingle();
        rows[0].VerifiableDenominator.Should().Be(20);
        rows[0].ConfirmedNumerator.Should().Be(15);
        rows[0].ConfirmedRate.Should().Be(0.75);
    }

    [Fact]
    public void BuildRows_keeps_the_sample_floor_and_counts_independent_for_each_engine()
    {
        IReadOnlyList<EngineVerificationConfirmedRateRow> rows =
            EngineVerificationConfirmedRateAggregation.BuildRows(
                [
                    new("inventory", FindingVerificationStatus.Materialized),
                    new(" INVENTORY ", FindingVerificationStatus.NotObserved),
                    new("topology", FindingVerificationStatus.Mitigated),
                    new("topology", FindingVerificationStatus.NotVerifiable),
                ],
                minSample: 2);

        rows.Should().HaveCount(2);
        EngineVerificationConfirmedRateRow inventory = rows.Should().ContainSingle(r => r.EngineType == "inventory").Which;
        inventory.VerifiableDenominator.Should().Be(2);
        inventory.ConfirmedNumerator.Should().Be(1);
        inventory.ConfirmedRate.Should().Be(0.5);

        EngineVerificationConfirmedRateRow topology = rows.Should().ContainSingle(r => r.EngineType == "topology").Which;
        topology.VerifiableDenominator.Should().Be(1);
        topology.ConfirmedNumerator.Should().Be(1);
        topology.ConfirmedRate.Should().BeNull("an unrelated engine's observations cannot satisfy its sample floor");
    }
}
