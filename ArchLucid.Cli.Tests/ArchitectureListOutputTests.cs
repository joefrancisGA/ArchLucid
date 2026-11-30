using System.Net;
using System.Text;
using System.Text.Json;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureListOutputTests
{
    [Fact]
    public async Task ListAsync_writes_empty_page_and_metadata_in_json_mode()
    {
        using HttpClient http = new(new EmptyArchitectureListHandler()) { BaseAddress = new Uri("http://localhost") };
        using StringWriter output = new();

        int result = await ArchitecturesCommand.ListAsync(new ArchLucidApiClient(http), ["--page", "4", "--page-size", "5", "--json"], output);

        Assert.Equal(CliExitCode.Success, result);
        using JsonDocument document = JsonDocument.Parse(output.ToString());
        JsonElement page = document.RootElement;
        Assert.Equal(0, page.GetProperty("Items").GetArrayLength());
        Assert.Equal(4, page.GetProperty("Page").GetInt32());
        Assert.Equal(5, page.GetProperty("PageSize").GetInt32());
        Assert.Equal(11, page.GetProperty("TotalCount").GetInt32());
        Assert.Equal(3, page.GetProperty("ArchivedHiddenCount").GetInt32());
    }

    private sealed class EmptyArchitectureListHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"items":[],"page":4,"pageSize":5,"totalCount":11,"archivedHiddenCount":3}""",
                    Encoding.UTF8,
                    "application/json"),
            });
    }
}
