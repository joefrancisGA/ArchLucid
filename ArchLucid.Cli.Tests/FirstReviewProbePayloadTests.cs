using System.Net;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FirstReviewProbePayloadTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("\"not an object\"")]
    [InlineData("{\"nodes\":{}}")]
    public async Task EvaluateAsync_records_a_failed_array_property_probe_and_keeps_collecting(string payload)
    {
        using HttpClient http = new(new ProbeHandler(payload)) { BaseAddress = new Uri("http://localhost/") };
        FirstReviewCompletionContract contract = new()
        {
            AcceptableStatusCodes = [200],
            LiveProbes =
            [
                new()
                {
                    Id = "provenance",
                    PathTemplate = "/first",
                    MinJsonArrayPropertyLength = new() { Property = "nodes", Min = 1 },
                },
                new() { Id = "later-signal", PathTemplate = "/later" },
            ],
        };

        IReadOnlyList<FirstReviewCompletionProbeResult> results = await FirstReviewCompletionProbe.EvaluateAsync(
            http, "example-run", new() { StatusRaw = "Committed" }, contract);

        Assert.Collection(results,
            first =>
            {
                Assert.Equal("provenance", first.SignalId);
                Assert.False(first.Success);
                Assert.Contains("nodes.length=0", first.Detail, StringComparison.Ordinal);
            },
            later =>
            {
                Assert.Equal("later-signal", later.SignalId);
                Assert.True(later.Success);
            });
    }

    private sealed class ProbeHandler(string payload) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(request.RequestUri?.AbsolutePath == "/first" ? payload : "{}"),
            });
    }
}
