using ArchLucid.Decisioning.Alerts;
using ArchLucid.Decisioning.Alerts.Composite;
using ArchLucid.Decisioning.Governance.PolicyPacks;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

/// <summary>
/// Tests for Policy Pack Governance Filter.
/// </summary>

[Trait("Suite", "Core")]
public sealed class PolicyPackGovernanceFilterTests
{
    private static AlertRule Rule(Guid id, string name = "r") =>
        new()
        {
            RuleId = id,
            Name = name,
            RuleType = "FindingCount",
            Severity = "Warning",
        };

    private static CompositeAlertRule Composite(Guid id, string name = "c") =>
        new()
        {
            CompositeRuleId = id,
            Name = name,
            Severity = "Warning",
            Operator = "And",
            Conditions = [],
        };

    [Fact]
    public void FilterAlertRules_EmptyPackList_ReturnsAll()
    {
        Guid a = Guid.NewGuid();
        Guid b = Guid.NewGuid();
        List<AlertRule> rules = [Rule(a), Rule(b)];
        PolicyPackContentDocument effective = new();

        List<AlertRule> filtered = PolicyPackGovernanceFilter.FilterAlertRules(rules, effective);

        filtered.Should().HaveCount(2);
    }

    [Fact]
    public void FilterAlertRules_NonEmptyPackList_KeepsOnlyListedIds()
    {
        Guid keep = Guid.NewGuid();
        Guid drop = Guid.NewGuid();
        List<AlertRule> rules = [Rule(keep), Rule(drop)];
        PolicyPackContentDocument effective = new()
        {
            AlertRuleIds = [keep]
        };

        List<AlertRule> filtered = PolicyPackGovernanceFilter.FilterAlertRules(rules, effective);

        filtered.Should().ContainSingle(r => r.RuleId == keep);
    }

    [Fact]
    public void FilterAlertRules_NonEmptyPackListWithNoMatches_ReturnsEmpty()
    {
        List<AlertRule> rules = [Rule(Guid.NewGuid())];
        PolicyPackContentDocument effective = new()
        {
            AlertRuleIds = [Guid.NewGuid()],
        };

        PolicyPackGovernanceFilter.FilterAlertRules(rules, effective).Should().BeEmpty();
    }

    [Fact]
    public void FilterCompositeRules_EmptyPackList_ReturnsAll()
    {
        Guid a = Guid.NewGuid();
        Guid b = Guid.NewGuid();
        List<CompositeAlertRule> rules = [Composite(a), Composite(b)];
        PolicyPackContentDocument effective = new();

        List<CompositeAlertRule> filtered = PolicyPackGovernanceFilter.FilterCompositeRules(rules, effective);

        filtered.Should().HaveCount(2);
    }

    [Fact]
    public void FilterCompositeRules_NonEmptyPackList_KeepsOnlyListedIds()
    {
        Guid keep = Guid.NewGuid();
        Guid drop = Guid.NewGuid();
        List<CompositeAlertRule> rules = [Composite(keep), Composite(drop)];
        PolicyPackContentDocument effective = new()
        {
            CompositeAlertRuleIds = [keep]
        };

        List<CompositeAlertRule> filtered = PolicyPackGovernanceFilter.FilterCompositeRules(rules, effective);

        filtered.Should().ContainSingle(r => r.CompositeRuleId == keep);
    }
}
