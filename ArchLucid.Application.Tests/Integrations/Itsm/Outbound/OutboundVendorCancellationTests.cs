using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Application.Integrations.AzureBoards.Outbound;
using ArchLucid.Application.Integrations.Itsm.Outbound;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.Integrations.Itsm.Outbound;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OutboundVendorCancellationTests
{
    private static readonly Uri Endpoint = new("https://vendor.example.test/api");
    private static readonly AuthenticationHeaderValue Authorization = new("Bearer", "test");

    [Theory]
    [InlineData("jira")]
    [InlineData("incident")]
    [InlineData("cmdb-read")]
    [InlineData("cmdb-create")]
    [InlineData("boards-create")]
    [InlineData("boards-projects")]
    [InlineData("boards-types")]
    public async Task Caller_cancellation_propagates_instead_of_returning_timeout(string operation)
    {
        using CancellationTokenSource caller = new();
        using StubHandler handler = new(operation, token =>
        {
            caller.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(token);
        });
        using HttpClient client = new(handler);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => InvokeAsync(operation, client, caller.Token));

        Assert.Equal(caller.Token, error.CancellationToken);
        Assert.Equal(operation == "cmdb-create" ? 2 : 1, handler.Calls);
    }

    [Theory]
    [InlineData("jira")]
    [InlineData("incident")]
    [InlineData("cmdb-read")]
    [InlineData("cmdb-create")]
    [InlineData("boards-create")]
    [InlineData("boards-projects")]
    [InlineData("boards-types")]
    public async Task Timeout_without_caller_cancellation_preserves_vendor_failure(string operation)
    {
        using StubHandler handler = new(operation, _ =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("Vendor timeout")));
        using HttpClient client = new(handler);

        (HttpStatusCode? status, string? detail) = await InvokeAsync(operation, client, CancellationToken.None);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Contains("timed out", detail, StringComparison.Ordinal);
        if (operation is "jira" or "incident" or "boards-create")
            Assert.Contains("before retrying", detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("jira")]
    [InlineData("incident")]
    [InlineData("cmdb-read")]
    [InlineData("cmdb-create")]
    [InlineData("boards-create")]
    [InlineData("boards-projects")]
    [InlineData("boards-types")]
    public async Task Pre_canceled_calls_do_not_contact_vendor(string operation)
    {
        using CancellationTokenSource caller = new();
        caller.Cancel();
        using StubHandler handler = new(operation, _ =>
            Task.FromException<HttpResponseMessage>(new InvalidOperationException("No outbound call expected")));
        using HttpClient client = new(handler);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => InvokeAsync(operation, client, caller.Token));

        Assert.Equal(0, handler.Calls);
    }

    private static async Task<(HttpStatusCode? Status, string? Detail)> InvokeAsync(
        string operation, HttpClient http, CancellationToken ct)
    {
        AzureBoardsOutboundIssueClient boards = new(http, NullLogger<AzureBoardsOutboundIssueClient>.Instance);
        ServiceNowOutboundIncidentClient serviceNow = new(http, NullLogger<ServiceNowOutboundIncidentClient>.Instance);
        switch (operation)
        {
            case "jira":
                JiraOutboundIssueClient jira = new(http, NullLogger<JiraOutboundIssueClient>.Instance);
                using (JsonDocument doc = JsonDocument.Parse("{}"))
                {
                    JiraOutboundIssueHttpResult result = await jira.CreateIssueAsync(Endpoint, Authorization, "PRJ",
                        "Review", doc.RootElement, "Task", "Medium", ct);
                    return (result.StatusCode, result.ErrorDetail);
                }
            case "incident":
                ServiceNowIncidentHttpResult incident = await serviceNow.CreateIncidentAsync(
                    Endpoint, Authorization, "Review", "Review details", "2", "2", null, ct);
                return (incident.StatusCode, incident.ErrorDetail);
            case "cmdb-read":
            case "cmdb-create":
                ServiceNowCmdbCiResolveResult ci = await serviceNow.TryResolveCmdbCiApplSysIdAsync(
                    Endpoint, Authorization, "Review system", operation == "cmdb-create", ct);
                return (ci.StatusCode, ci.ErrorDetail);
            case "boards-create":
                AzureBoardsOutboundIssueHttpResult item = await boards.CreateWorkItemAsync(
                    Endpoint, Authorization, "Review", "Review details", 2, null, null, null, ct);
                return (item.StatusCode, item.ErrorDetail);
            case "boards-projects":
                AzureBoardsProjectsHttpResult projects = await boards.ListProjectsAsync(Endpoint, Authorization, ct);
                return (projects.StatusCode, projects.ErrorDetail);
            case "boards-types":
                AzureBoardsWorkItemTypesHttpResult types = await boards.ListWorkItemTypesAsync(Endpoint, Authorization, ct);
                return (types.StatusCode, types.ErrorDetail);
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
    }

    private sealed class StubHandler(string operation, Func<CancellationToken, Task<HttpResponseMessage>> fail) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            if (operation == "cmdb-create" && request.Method == HttpMethod.Get)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"result\":[]}") });

            return fail(cancellationToken);
        }
    }
}
