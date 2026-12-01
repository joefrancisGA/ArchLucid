using System.Globalization;

using ArchLucid.Decisioning.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class DecisionRuleSetHashTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComputeHash_is_independent_of_host_culture(bool useTiedPriorityRuleIds)
    {
        DecisionRuleSet ruleSet = new()
        {
            Rules = useTiedPriorityRuleIds
                ? [new() { RuleId = "z-rule", Priority = 5 }, new() { RuleId = "ä-rule", Priority = 5 }]
                : [new() { RuleId = "stable-rule", Criteria = new() { ["z-key"] = "one", ["ä-key"] = "two" } }],
        };
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            ruleSet.ComputeHash();
            string firstHash = ruleSet.RuleSetHash;

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
            ruleSet.ComputeHash();

            ruleSet.RuleSetHash.Should().Be(firstHash);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
