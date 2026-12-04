using ArchLucid.Contracts.Common;
using ArchLucid.Core.Governance.PolicyPacks;

namespace ArchLucid.Core.Tests.Governance.PolicyPacks;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PilotModeGovernanceScopeTests
{
    [Fact]
    public void Nested_focused_scope_restores_the_outer_focused_context()
    {
        using (PilotModeGovernanceScope.Begin(CloudProvider.Azure))
        {
            using (PilotModeGovernanceScope.Begin(CloudProvider.Aws))
            {
                AssertContext(true, CloudProvider.Aws);
            }

            AssertContext(true, CloudProvider.Azure);
        }

        AssertContext(false, CloudProvider.None);
    }

    [Fact]
    public void Focused_scope_restores_the_outer_cloud_only_context()
    {
        using (PilotModeGovernanceScope.BeginCloudTarget(CloudProvider.Gcp))
        {
            AssertContext(false, CloudProvider.Gcp);

            using (PilotModeGovernanceScope.Begin(CloudProvider.Aws))
            {
                AssertContext(true, CloudProvider.Aws);
            }

            AssertContext(false, CloudProvider.Gcp);
        }

        AssertContext(false, CloudProvider.None);
    }

    [Fact]
    public async Task Cloud_only_scope_preserves_focused_mode_and_restores_provider_after_an_await()
    {
        using (PilotModeGovernanceScope.Begin(CloudProvider.Azure))
        {
            using (PilotModeGovernanceScope.BeginCloudTarget(CloudProvider.Gcp))
            {
                await Task.Yield();
                AssertContext(true, CloudProvider.Gcp);
            }

            AssertContext(true, CloudProvider.Azure);
        }

        AssertContext(false, CloudProvider.None);
    }

    [Fact]
    public void Policy_reference_scope_activates_and_unknown_inputs_do_not_clear_context()
    {
        using (PilotModeGovernanceScope.BeginFromPolicyReferences(
                   [FocusedPilotModePolicyPacks.ReferenceToken], CloudProvider.Aws))
        {
            using (PilotModeGovernanceScope.BeginFromPolicyReferences(["unrelated-policy"]))
            {
                AssertContext(true, CloudProvider.Aws);
            }

            AssertContext(true, CloudProvider.Aws);
        }

        AssertContext(false, CloudProvider.None);
    }

    [Fact]
    public async Task Canceling_one_parallel_scope_restores_its_parent_without_mutating_its_sibling()
    {
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var canceled = new CancellationTokenSource();
        using var outer = PilotModeGovernanceScope.Begin(CloudProvider.Azure);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelableReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var disposed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task sibling = Task.Run(async () =>
        {
            using (PilotModeGovernanceScope.BeginCloudTarget(CloudProvider.Gcp))
            {
                ready.TrySetResult();
                await disposed.Task.WaitAsync(budget.Token);
                AssertContext(true, CloudProvider.Gcp);
            }
            AssertContext(true, CloudProvider.Azure);
        });

        Task cancelable = Task.Run(async () =>
        {
            try
            {
                using (PilotModeGovernanceScope.Begin(CloudProvider.Aws))
                {
                    AssertContext(true, CloudProvider.Aws);
                    cancelableReady.TrySetResult();
                    await Task.Delay(Timeout.InfiniteTimeSpan, canceled.Token);
                }
            }
            catch (OperationCanceledException) when (canceled.IsCancellationRequested)
            {
                AssertContext(true, CloudProvider.Azure);
                throw;
            }
            finally
            {
                disposed.TrySetResult();
            }
        });

        await Task.WhenAll(ready.Task, cancelableReady.Task).WaitAsync(budget.Token);
        AssertContext(true, CloudProvider.Azure);
        canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelable);
        await sibling.WaitAsync(budget.Token);
        AssertContext(true, CloudProvider.Azure);
    }

    private static void AssertContext(bool focused, CloudProvider cloudProvider)
    {
        Assert.Equal(focused, PilotModeGovernanceScope.IsActive);
        Assert.Equal(cloudProvider, PilotModeGovernanceScope.ActiveCloudProvider);
    }
}
