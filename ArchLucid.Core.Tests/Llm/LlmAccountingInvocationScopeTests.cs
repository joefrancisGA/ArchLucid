using ArchLucid.Contracts.Common;
using ArchLucid.Core.Llm;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Llm;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class LlmAccountingInvocationScopeTests
{
    [Fact]
    public async Task Sibling_invocations_keep_independent_attribution_while_both_are_active()
    {
        using var parent = LlmAccountingInvocationScope.Begin(AgentType.Topology);
        TaskCompletionSource releaseAsk = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseJudge = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var ask = ObserveAsync(LlmInvokeKind.Ask, null, releaseAsk.Task);
        var judge = ObserveAsync(LlmInvokeKind.SemanticJudge, AgentType.Critic, releaseJudge.Task);

        var parentWhileBothAreActive = LlmAccountingInvocationScope.GetCurrent();
        releaseAsk.SetResult();
        var observedAsk = await ask;
        releaseJudge.SetResult();
        var observedJudge = await judge;

        parentWhileBothAreActive!.Value.InvokeKind.Should().Be(LlmInvokeKind.Primary);
        parentWhileBothAreActive.Value.AgentKind.Should().Be(AgentType.Topology);
        observedAsk.Kind.Should().Be(LlmInvokeKind.Ask);
        observedAsk.Agent.Should().BeNull();
        observedJudge.Kind.Should().Be(LlmInvokeKind.SemanticJudge);
        observedJudge.Agent.Should().Be(AgentType.Critic);

        static async Task<(LlmInvokeKind? Kind, AgentType? Agent)> ObserveAsync(
            LlmInvokeKind kind,
            AgentType? agent,
            Task release)
        {
            using var scope = LlmAccountingInvocationScope.Begin(kind, agent);
            await release;
            var observed = LlmAccountingInvocationScope.GetCurrent();
            return (observed?.InvokeKind, observed?.AgentKind);
        }
    }

    [Fact]
    public async Task Nested_scope_restores_outer_invocation_after_await()
    {
        LlmAccountingInvocationScope? initial = LlmAccountingInvocationScope.GetCurrent();
        using (LlmAccountingInvocationScope.Begin(AgentType.Topology))
        {
            using (LlmAccountingInvocationScope.Begin(LlmInvokeKind.SemanticJudge, AgentType.Critic))
            {
                await Task.Yield();
                LlmAccountingInvocationScope.GetCurrent()!.Value.InvokeKind.Should().Be(LlmInvokeKind.SemanticJudge);
            }

            LlmAccountingInvocationScope.GetCurrent()!.Value.AgentKind.Should().Be(AgentType.Topology);
            LlmAccountingInvocationScope.GetCurrent()!.Value.InvokeKind.Should().Be(LlmInvokeKind.Primary);
        }

        LlmAccountingInvocationScope.GetCurrent().Should().Be(initial);
    }
}
