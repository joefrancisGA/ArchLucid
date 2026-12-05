using ArchLucid.AgentRuntime.Evaluation;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.AgentRuntime.Tests.Evaluation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentOutputFaithfulnessDeadlineTests
{
    private const string ValidScore = """{"faithfulnessScore":0.82}""";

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
        AgentOutputFaithfulnessEvaluator evaluator = CreateEvaluator(services, timeoutSeconds: 30);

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
        AgentOutputFaithfulnessEvaluator evaluator = CreateEvaluator(services, timeoutSeconds: 1);

        double? score = await EvaluateAsync(evaluator, CancellationToken.None);
        Assert.True(returnedAfterDeadline);
        Assert.Null(score);
    }

    [Fact]
    public async Task Score_returned_before_the_deadline_is_preserved()
    {
        using ServiceProvider services = CreateServices(_ => Task.FromResult(ValidScore));
        AgentOutputFaithfulnessEvaluator evaluator = CreateEvaluator(services, timeoutSeconds: 30);

        Assert.Equal(0.82, await EvaluateAsync(evaluator, CancellationToken.None));
    }

    private static Task<double?> EvaluateAsync(AgentOutputFaithfulnessEvaluator evaluator, CancellationToken token) =>
        evaluator.TryEvaluateAsync("trace-1", """{"claims":[]}""",
            new AgentEvidencePackage
            {
                SystemName = "Invoice archive",
                Request = new RequestEvidence { Description = "Store archived invoices." },
            },
            token);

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

    private static AgentOutputFaithfulnessEvaluator CreateEvaluator(ServiceProvider services, int timeoutSeconds)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext { TenantId = Guid.NewGuid() });

        return new(services.GetRequiredService<IServiceScopeFactory>(), scope.Object,
            Monitor(new AgentOutputLlmFaithfulnessOptions { Enabled = true, TimeoutSeconds = timeoutSeconds }),
            Monitor(new AgentOutputQualityGateOptions { Enabled = true }),
            Monitor(new AgentExecutionOptions { Mode = "Real" }),
            NullLogger<AgentOutputFaithfulnessEvaluator>.Instance);
    }

    private static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        Mock<IOptionsMonitor<T>> monitor = new(MockBehavior.Strict);
        monitor.Setup(x => x.CurrentValue).Returns(value);
        return monitor.Object;
    }
}
