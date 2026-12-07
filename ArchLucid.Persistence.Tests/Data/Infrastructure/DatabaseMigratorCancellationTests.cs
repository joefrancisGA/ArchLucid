using ArchLucid.Persistence.Data.Infrastructure;

namespace ArchLucid.Persistence.Tests.Data.Infrastructure;

[Trait("Category", "Unit")]
public sealed class DatabaseMigratorCancellationTests
{
    [Fact]
    public async Task Run_with_precanceled_token_does_not_start_migration()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Func<Task> act = () => DatabaseMigrator.Run("Server=ignored;Database=ignored;Encrypt=True;", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task RunTenant_with_precanceled_token_does_not_start_migration()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Func<Task> act = () => DatabaseMigrator.RunTenant("Server=ignored;Database=ignored;Encrypt=True;", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}