using ArchLucid.Application.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationPolicyPinStateTests
{
    [Fact]
    public void TryMarkChanged_returns_false_when_revision_unchanged()
    {
        ConditionalRiskAcceptanceRevalidationPolicyPinState state = new();

        state.TryMarkChanged("sha-1").Should().BeTrue();
        state.TryMarkChanged("sha-1").Should().BeFalse();
        state.TryMarkChanged("sha-2").Should().BeTrue();
    }
}