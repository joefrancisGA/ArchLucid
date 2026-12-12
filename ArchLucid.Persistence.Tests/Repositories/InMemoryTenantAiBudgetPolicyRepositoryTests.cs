using ArchLucid.Core.AiUsage;
using ArchLucid.Persistence.AiUsage;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InMemoryTenantAiBudgetPolicyRepositoryTests
{
    [Fact]
    public async Task Canceled_provisioning_leaves_the_budget_policy_absent()
    {
        InMemoryTenantAiBudgetPolicyRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            repository.EnsureDefaultTrialPolicyIfAbsentAsync(
                tenantId, 25m, DateTimeOffset.UtcNow.AddDays(1), new CancellationToken(canceled: true)));

        Assert.Null(await repository.GetByTenantIdAsync(tenantId));
    }

    [Fact]
    public async Task Concurrent_provisioning_preserves_the_winning_budget()
    {
        InMemoryTenantAiBudgetPolicyRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset trialExpiration = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<(int Budget, bool Inserted)>[] attempts = Enumerable.Range(1, 16).Select(async budget =>
        {
            await start.Task;
            bool inserted = await repository.EnsureDefaultTrialPolicyIfAbsentAsync(tenantId, budget, trialExpiration);
            return (Budget: budget, Inserted: inserted);
        }).ToArray();

        start.SetResult();
        (int Budget, bool Inserted)[] outcomes = await Task.WhenAll(attempts);
        (int Budget, bool Inserted) winner = Assert.Single(outcomes, static attempt => attempt.Inserted);
        Assert.Equal(15, outcomes.Count(static attempt => !attempt.Inserted));
        TenantAiBudgetPolicyRow? stored = await repository.GetByTenantIdAsync(tenantId);

        Assert.NotNull(stored);
        Assert.Equal((decimal)winner.Budget, stored.BudgetAmountUsd);
        Assert.Equal(tenantId, stored.TenantId);
        Assert.Equal(trialExpiration, stored.TrialExpirationUtc);
    }
}
