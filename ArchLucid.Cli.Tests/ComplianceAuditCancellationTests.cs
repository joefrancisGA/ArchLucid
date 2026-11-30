using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ComplianceAuditCancellationTests
{
    [Fact]
    public async Task TryFetchAsync_propagates_caller_cancellation()
    {
        using CancellationTokenSource caller = new();
        using HttpClient http = new(new CancelingHandler(caller)) { BaseAddress = new Uri("http://localhost/") };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ComplianceReportAuditLiveSampleFetcher.TryFetchAsync(http, caller.Token));
    }

    [Fact]
    public async Task TryFetchAsync_keeps_transport_cancellation_nonfatal_without_caller_cancellation()
    {
        using HttpClient http = new(new CancelingHandler(null)) { BaseAddress = new Uri("http://localhost/") };

        ComplianceReportAuditLiveSample result =
            await ComplianceReportAuditLiveSampleFetcher.TryFetchAsync(http, CancellationToken.None);

        Assert.False(result.ApiReached);
        Assert.NotNull(result.ErrorNote);
    }

    private sealed class CancelingHandler(CancellationTokenSource? caller) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            caller?.Cancel();
            return Task.FromException<HttpResponseMessage>(new TaskCanceledException("Transport canceled."));
        }
    }
}
