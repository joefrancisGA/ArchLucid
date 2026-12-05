using ArchLucid.AgentRuntime.Evaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.AgentRuntime.Tests.Evaluation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentOutputLlmSemanticJudgeDeadlineTests
{
    private const string ValidScore = """{"overallQuality":0.82}""";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Caller_cancellation_wins_over_a_late_provider_response(bool throwsOrdinaryError)
    {
        using CancellationTokenSource caller = new();
        using ServiceProvider services = CreateServices(_ =>
        {
            caller.Cancel();
            return throwsOrdinaryError
                ? Task.FromException<string>(new InvalidOperationException("provider failed after cancellation"))
                : Task.FromResult(ValidScore);
        });
        AgentOutputLlmSemanticJudge evaluator = CreateEvaluator(services, timeoutSeconds: 30);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => EvaluateAsync(evaluator, caller.Token));

        Assert.Equal(caller.Token, error.CancellationToken);
    }

    [Fact]
    public async Task Score_returned_after_the_judge_deadline_is_not_accepted()
    {
        bool returnedAfterDeadline = false;
        using ServiceProvider services = CreateServices(async token =>
        {
            TaskCompletionSource deadline = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using CancellationTokenRegistration registration = token.Register(() => deadline.TrySetResult());
            await deadline.Task.WaitAsync(TimeSpan.FromSeconds(8));
            returnedAfterDeadline = token.IsCancellationRequested;
            return ValidScore;
        });
        AgentOutputLlmSemanticJudge evaluator = CreateEvaluator(services, timeoutSeconds: 1);

        AgentOutputLlmJudgeParsedResult? score = await EvaluateAsync(evaluator, CancellationToken.None);
        Assert.True(returnedAfterDeadline);
        Assert.Null(score);
    }

    [Fact]
    public async Task Score_returned_before_the_deadline_is_preserved()
    {
        using ServiceProvider services = CreateServices(_ => Task.FromResult(ValidScore));
        AgentOutputLlmSemanticJudge evaluator = CreateEvaluator(services, timeoutSeconds: 30);

        AgentOutputLlmJudgeParsedResult? score = await EvaluateAsync(evaluator, CancellationToken.None);

        Assert.NotNull(score);
        Assert.Equal(0.82, score.OverallQuality);
    }

    [Fact]
    public async Task Expired_sample_does_not_skew_the_median_of_accepted_scores()
    {
        int calls = 0;
        bool returnedAfterDeadline = false;
        using ServiceProvider services = CreateServices(async token =>
        {
            if (Interlocked.Increment(ref calls) == 1)
                return ValidScore;

            TaskCompletionSource deadline = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using CancellationTokenRegistration registration = token.Register(() => deadline.TrySetResult());
            await deadline.Task.WaitAsync(TimeSpan.FromSeconds(8));
            returnedAfterDeadline = token.IsCancellationRequested;
            return """{"overallQuality":0.2}""";
        });
        AgentOutputLlmSemanticJudge evaluator = CreateEvaluator(services, timeoutSeconds: 1, sampleCount: 2);

        AgentOutputLlmJudgeParsedResult? score = await EvaluateAsync(evaluator, CancellationToken.None);

        Assert.Equal(2, calls);
        Assert.True(returnedAfterDeadline);
        Assert.NotNull(score);
        Assert.Equal(1, score.InvocationCount);
        Assert.Equal(0.82, score.OverallQuality);
    }

    private static Task<AgentOutputLlmJudgeParsedResult?> EvaluateAsync(
        AgentOutputLlmSemanticJudge evaluator, CancellationToken token) =>
        evaluator.TryJudgeAsync("trace-1", """{"claims":[]}""", AgentType.Topology, token);

    private static ServiceProvider CreateServices(Func<CancellationToken, Task<string>> complete)
    {
        Mock<IAgentCompletionClient> client = new(MockBehavior.Strict);
        client.Setup(x => x.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), null, null,
                It.IsAny<CancellationToken>()))
            .Returns((string _, string _, int? _, float? _, CancellationToken token) => complete(token));
        Mock<ILlmJudgeBudgetTracker> budget = new(MockBehavior.Strict);
        budget.Setup(x => x.TryPeekWithinBudgetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        return new ServiceCollection()
            .AddKeyedSingleton(AgentOutputLlmJudgeCompletionServiceKey.Value, client.Object)
            .AddSingleton(budget.Object)
            .BuildServiceProvider();
    }

    private static AgentOutputLlmSemanticJudge CreateEvaluator(ServiceProvider services, int timeoutSeconds, int sampleCount = 1)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext { TenantId = Guid.NewGuid() });

        return new(services.GetRequiredService<IServiceScopeFactory>(), scope.Object,
            Monitor(new AgentOutputLlmSemanticJudgeOptions
            {
                Enabled = true,
                TimeoutSeconds = timeoutSeconds,
                JudgeInvocationCount = sampleCount,
            }),
            Monitor(new AgentExecutionOptions { Mode = "Real" }),
            NullLogger<AgentOutputLlmSemanticJudge>.Instance);
    }

    private static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        Mock<IOptionsMonitor<T>> monitor = new(MockBehavior.Strict);
        monitor.Setup(x => x.CurrentValue).Returns(value);
        return monitor.Object;
    }
}
