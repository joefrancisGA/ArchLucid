using ArchLucid.Decisioning.Compliance.Models;
using ArchLucid.Decisioning.Compliance.Loaders;

using FluentAssertions;

using Moq;

namespace ArchLucid.Decisioning.Tests.Compliance.Loaders;
[Trait("Category", "Unit")]

public sealed class MergedComplianceRulePackLoaderTests
{
    [Fact]
    public async Task LoadAsync_merges_rules_from_two_files()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "Compliance", "RulePacks");
        string defaultFile = Path.Combine(dir, "default-compliance.rules.json");
        string gaFile = Path.Combine(dir, "ga-starter-compliance.rules.json");

        File.Exists(defaultFile).Should().BeTrue($"expected {defaultFile}");
        File.Exists(gaFile).Should().BeTrue($"expected {gaFile}");

        MergedComplianceRulePackLoader sut = new([new FileComplianceRulePackLoader(defaultFile), new FileComplianceRulePackLoader(gaFile)]);

        ComplianceRulePack pack = await sut.LoadAsync(CancellationToken.None);

        pack.Rules.Should().HaveCountGreaterThan(45);
        pack.Rules.Should().Contain(r => r.RuleId == "ai-gov-001");
        pack.Rules.Should().Contain(r => r.RuleId == "sec-base-025");
        pack.Rules.Should().Contain(r => r.RuleId == "sec-base-030");
    }

    [Fact]
    public async Task LoadAsync_fingerprint_reflects_changes_to_the_second_input_pack()
    {
        using CancellationTokenSource cancellation = new();
        CancellationToken token = cancellation.Token;
        IComplianceRulePackLoader first = FixedHashLoader("first-pack-v1", token);
        MergedComplianceRulePackLoader original = new([first, FixedHashLoader("second-pack-v1", token)]);
        MergedComplianceRulePackLoader changed = new([first, FixedHashLoader("second-pack-v2", token)]);

        string originalHash = (await original.LoadAsync(token)).RulePackHash;
        string repeatedHash = (await original.LoadAsync(token)).RulePackHash;
        string changedHash = (await changed.LoadAsync(token)).RulePackHash;

        originalHash.Should().NotBeNullOrWhiteSpace();
        repeatedHash.Should().Be(originalHash);
        changedHash.Should().NotBe(originalHash);
    }

    private static IComplianceRulePackLoader FixedHashLoader(string fingerprint, CancellationToken token)
    {
        Mock<IComplianceRulePackLoader> loader = new(MockBehavior.Strict);

        // Accept any token to keep the test focused on fingerprint behavior, and return a new pack per call
        // to avoid shared mutable state across invocations.
        loader
            .Setup(x => x.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ComplianceRulePack { RulePackHash = fingerprint });

        return loader.Object;
    }
}
