using System.Net;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RealModeSmokePollingDeadlineTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProbeAsync_bounds_both_the_http_request_and_the_wait_between_polls(bool stallHttp)
    {
        using HttpClient http = new(new PollHandler(stallHttp)) { BaseAddress = new Uri("http://localhost/") };
        using CancellationTokenSource safetyTimeout = new(TimeSpan.FromSeconds(3));

        var result = await new RealModeSmokePollRunProbe(http).ProbeAsync(
            "example-run", new() { TimeoutSeconds = 1, PollIntervalSeconds = 30 }, safetyTimeout.Token);

        Assert.False(result.Step.Passed);
        Assert.Contains("Timed out after 1s", result.Step.Detail, StringComparison.Ordinal);
        Assert.Equal(stallHttp ? null : "Queued", result.FinalStatus);
        Assert.False(safetyTimeout.IsCancellationRequested);
    }

    [Fact]
    public async Task ProbeAsync_preserves_external_cancellation()
    {
        using HttpClient http = new(new PollHandler(stallHttp: true)) { BaseAddress = new Uri("http://localhost/") };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new RealModeSmokePollRunProbe(http)
            .ProbeAsync("example-run", new() { TimeoutSeconds = 5 }, new CancellationToken(canceled: true)));
    }

    private sealed class PollHandler(bool stallHttp) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (stallHttp)
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"run":{"status":"Queued"}}""", System.Text.Encoding.UTF8, "application/json"),
            };
        }
    }
}
