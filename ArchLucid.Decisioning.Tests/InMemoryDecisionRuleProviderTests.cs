using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Rules;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class InMemoryDecisionRuleProviderTests
{
    [Fact]
    public async Task GetRuleSetAsync_preserves_rule_identity_and_hash_across_reads()
    {
        InMemoryDecisionRuleProvider provider = new();

        DecisionRuleSet first = await provider.GetRuleSetAsync(CancellationToken.None);
        DecisionRuleSet second = await provider.GetRuleSetAsync(CancellationToken.None);

        first.Rules.Select(rule => rule.RuleId).Should().OnlyHaveUniqueItems();
        second.Rules.Select(rule => rule.RuleId).Should().Equal(first.Rules.Select(rule => rule.RuleId));
        second.RuleSetHash.Should().Be(first.RuleSetHash).And.NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetRuleSetAsync_returns_fresh_rules_when_a_caller_mutates_its_copy()
    {
        InMemoryDecisionRuleProvider provider = new();
        DecisionRuleSet first = await provider.GetRuleSetAsync(CancellationToken.None);
        string originalName = first.Rules[0].Name;
        first.Rules[0].Name = "Changed by caller";
        first.Rules[0].Criteria["added"] = "value";

        DecisionRuleSet second = await provider.GetRuleSetAsync(CancellationToken.None);

        second.Rules[0].Name.Should().Be(originalName);
        second.Rules[0].Criteria.Should().NotContainKey("added");
    }
}
