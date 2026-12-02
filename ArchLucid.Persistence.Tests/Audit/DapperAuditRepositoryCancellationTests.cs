using ArchLucid.Core.Audit;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Connections;

using Moq;

using Polly;

namespace ArchLucid.Persistence.Tests.Audit;

[Trait("Category", "Unit")]
public sealed class DapperAuditRepositoryCancellationTests
{
    [Fact]
    public async Task AppendAsync_cancels_backoff_without_opening_another_connection()
    {
        using CancellationTokenSource cancellation = new();
        CancellationToken ct = cancellation.Token;
        IAsyncPolicy policy = Policy.Handle<InvalidOperationException>().WaitAndRetryAsync(
            retryCount: 1,
            sleepDurationProvider: _ => TimeSpan.FromMilliseconds(100),
            onRetry: (_, _) => cancellation.Cancel());
        Mock<IAuditSqlRetryPolicyProvider> provider = new();
        provider.Setup(value => value.GetRetryPolicy()).Returns(policy);
        Mock<ISqlConnectionFactory> write = new();
        write.Setup(value => value.CreateOpenConnectionAsync(ct))
            .ThrowsAsync(new InvalidOperationException("Simulated transient connection failure."));
        DapperAuditRepository repository = new(
            write.Object,
            new TestReadOnlyDbConnectionFactory(write.Object),
            provider.Object);

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => repository.AppendAsync(new AuditEvent(), ct));

        Assert.Equal(ct, exception.CancellationToken);
        write.Verify(value => value.CreateOpenConnectionAsync(ct), Times.Once);
    }
}
