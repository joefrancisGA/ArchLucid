using System.Net;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
public sealed class ArchLucidApiClientCancellationTests
{
    [Theory]
    [InlineData("draft")]
    [InlineData("health")]
    [InlineData("comparison")]
    [InlineData("run")]
    [InlineData("bounded")]
    public async Task Canceled_http_operation_is_not_reported_as_an_api_failure(string path)
    {
        using HttpClient http = CreateHttp(ct => Task.FromCanceled<HttpResponseMessage>(ct));
        ArchLucidApiClient client = new(http);
        CancellationToken canceled = new(canceled: true);
        Guid id = Guid.NewGuid();
        Func<Task> action = path switch
        {
            "draft" => () => client.GetDraftQuestionsAsync(id, canceled),
            "health" => () => client.CheckHealthAsync(canceled),
            "comparison" => () => client.GetComparisonSummaryAsync(id.ToString("D"), canceled),
            "run" => () => client.GetRunAsync(id.ToString("D"), canceled),
            "bounded" => () => client.GetBoundedUtf8BodyAsync("/version", 32, canceled),
            _ => throw new ArgumentOutOfRangeException(nameof(path)),
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(action);
    }

    [Fact]
    public async Task Draft_transport_timeout_without_caller_cancellation_keeps_the_timeout_result()
    {
        using HttpClient http = CreateHttp(_ => Task.FromException<HttpResponseMessage>(
            new TaskCanceledException("Simulated HTTP timeout.")));
        ArchLucidApiClient client = new(http);

        var result = await client.GetDraftQuestionsAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("Request timed out.", result.Error);
    }

    [Theory]
    [InlineData(int.MaxValue, "ok", false)]
    [InlineData(1, "o", true)]
    public async Task Bounded_probe_reads_small_body_at_extreme_and_ordinary_limits(
        int limit, string expectedPreview, bool expectedTruncated)
    {
        using HttpClient http = CreateHttp(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") }));
        ArchLucidApiClient client = new(http);

        (int code, string bodyPreview, bool bodyTruncated) =
            await client.GetBoundedUtf8BodyAsync("/version", limit, CancellationToken.None);

        Assert.Equal(200, code);
        Assert.Equal(expectedPreview, bodyPreview);
        Assert.Equal(expectedTruncated, bodyTruncated);
    }

    private static HttpClient CreateHttp(Func<CancellationToken, Task<HttpResponseMessage>> response) =>
        new(new TestHandler(response)) { BaseAddress = new Uri("http://localhost") };

    private sealed class TestHandler(Func<CancellationToken, Task<HttpResponseMessage>> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            response(cancellationToken);
    }
}
