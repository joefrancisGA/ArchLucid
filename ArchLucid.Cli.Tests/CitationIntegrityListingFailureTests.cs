using System.Net;
using System.Text;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CitationIntegrityListingFailureTests
{
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task RunWithApiAsync_does_not_pass_when_the_run_listing_is_unavailable(HttpStatusCode status, string body)
    {
        using HttpClient http = new(new ListHandler(status, body)) { BaseAddress = new Uri("http://localhost/") };

        CitationIntegrityReport report = await new CitationIntegrityRunner()
            .RunWithApiAsync(".", http, new(), new());

        CitationIntegrityReport withOutput = report.WithOutputMetadata("result.json", "result.md");
        Assert.Equal(CitationIntegrityVerdict.Fail, withOutput.OverallVerdict);
        Assert.Equal(0, withOutput.SampleSize);
        Assert.False(withOutput.FailThresholdExceeded);
        Assert.NotNull(withOutput.SamplingError);
        Assert.Contains(withOutput.SamplingError, CitationIntegrityCommand.BuildMarkdown(withOutput), StringComparison.Ordinal);
        Assert.DoesNotContain("Pass", CitationIntegrityCommand.BuildMarkdown(withOutput), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RunWithApiAsync_preserves_a_successful_empty_listing()
    {
        using HttpClient http = new(new ListHandler(HttpStatusCode.OK, """{"items":[]}""")) { BaseAddress = new Uri("http://localhost/") };

        CitationIntegrityReport report = await new CitationIntegrityRunner()
            .RunWithApiAsync(".", http, new(), new());

        Assert.Equal(CitationIntegrityVerdict.Pass, report.OverallVerdict);
        Assert.Equal(0, report.SampleSize);
        Assert.Null(report.SamplingError);
    }

    private sealed class ListHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}
