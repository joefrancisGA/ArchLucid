using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ProvenanceKindRulesTests
{
    [Theory]
    [InlineData(ProvenanceKind.AiInference, true)]
    [InlineData(ProvenanceKind.ObservedFact, false)]
    [InlineData(ProvenanceKind.DerivedFact, false)]
    [InlineData(ProvenanceKind.DeterministicInference, false)]
    [InlineData(ProvenanceKind.HumanAssertion, false)]
    public void ForbidsConfirmedConfidence_true_only_for_AiInference(ProvenanceKind kind, bool expected)
    {
        ProvenanceKindRules.ForbidsConfirmedConfidence(kind).Should().Be(expected);
    }
}
