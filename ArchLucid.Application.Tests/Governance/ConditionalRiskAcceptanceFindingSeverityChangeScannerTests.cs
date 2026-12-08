using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceFindingSeverityChangeScannerTests
{
    [Fact]
    public void Returns_empty_when_prior_snapshot_missing()
    {
        IReadOnlyList<string> touched = ConditionalRiskAcceptanceFindingSeverityChangeScanner.ListTouchedFindingIds(
            priorFindings: null,
            currentFindings: [Finding("a", FindingSeverity.Error)]);

        touched.Should().BeEmpty();
    }

    [Fact]
    public void Returns_new_findings_at_or_above_warning()
    {
        Finding prior = Finding("a", FindingSeverity.Warning);

        IReadOnlyList<string> touched = ConditionalRiskAcceptanceFindingSeverityChangeScanner.ListTouchedFindingIds(
            [prior],
            [Finding("a", FindingSeverity.Warning), Finding("c", FindingSeverity.Warning)]);

        touched.Should().ContainSingle().Which.Should().Be("c");
    }

    [Fact]
    public void Returns_ids_only_when_severity_changed()
    {
        Finding priorA = Finding("a", FindingSeverity.Warning);
        Finding priorB = Finding("b", FindingSeverity.Error);
        Finding currentA = Finding("a", FindingSeverity.Critical);
        Finding currentB = Finding("b", FindingSeverity.Error);
        Finding currentC = Finding("c", FindingSeverity.Warning);

        IReadOnlyList<string> touched = ConditionalRiskAcceptanceFindingSeverityChangeScanner.ListTouchedFindingIds(
            [priorA, priorB],
            [currentA, currentB, currentC]);

        touched.Should().BeEquivalentTo(["a", "c"]);
    }

    private static Finding Finding(string id, FindingSeverity severity) =>
        new() { FindingId = id, Severity = severity, FindingType = "t", Category = "c", EngineType = "e", Title = "title", Rationale = "r" };
}