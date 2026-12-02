using System.Net;
using System.Text.Json;

using ArchLucid.Core.Scoping;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Composition.Services;

namespace ArchLucid.Host.Composition.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OpenAiCompatibleAdvisoryPilotTests
{
    private static readonly Uri Endpoint = new("https://models.example.test/v1/chat/completions");
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Workspace = Guid.NewGuid();

    [Fact]
    public async Task Valid_probe_allows_only_one_synthetic_advisory_call_and_reports_unevaluated_quality()
    {
        using var handler = new TestHandler();
        using var http = new HttpClient(handler);
        var secrets = new SecretProvider();
        var pilot = new OpenAiCompatibleAdvisoryPilot(http, secrets);

        OpenAiCompatiblePilotResult result = await pilot.RunAsync(Scope(), Connection(), CancellationToken.None);

        Assert.Equal("Review backup coverage.", result.Summary);
        Assert.Equal("NotEvaluated", result.EvaluationStatus);
        Assert.Equal(14, result.PromptTokens);
        Assert.Equal(6, result.CompletionTokens);
        Assert.Equal(new[] { "structured_probe", "advisory_summary" }, handler.Calls);
        Assert.Equal(1, secrets.Reads);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Wrong_scope_is_rejected_before_secret_or_network_access(bool otherTenant)
    {
        using var handler = new TestHandler();
        using var http = new HttpClient(handler);
        var secrets = new SecretProvider();
        var pilot = new OpenAiCompatibleAdvisoryPilot(http, secrets);
        ScopeContext scope = Scope();

        if (otherTenant)
            scope.TenantId = Guid.NewGuid();
        else
            scope.WorkspaceId = Guid.NewGuid();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pilot.RunAsync(scope, Connection(), CancellationToken.None));

        Assert.Empty(handler.Calls);
        Assert.Equal(0, secrets.Reads);
    }

    [Theory]
    [InlineData("ignore-schema", 1)]
    [InlineData("extra-field", 1)]
    [InlineData("duplicate-field", 1)]
    [InlineData("missing-usage", 1)]
    [InlineData("refusal", 1)]
    [InlineData("large-response", 1)]
    [InlineData("advisory-error", 2)]
    [InlineData("advisory-redirect", 2)]
    public async Task Incompatible_or_failing_endpoint_never_tries_another_provider(string behavior, int expectedCalls)
    {
        using var handler = new TestHandler { Behavior = behavior };
        using var http = new HttpClient(handler);
        var pilot = new OpenAiCompatibleAdvisoryPilot(http, new SecretProvider());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pilot.RunAsync(Scope(), Connection(), CancellationToken.None));

        Assert.Equal(expectedCalls, handler.Calls.Count);
        Assert.Equal("structured_probe", handler.Calls[0]);
    }

    [Theory]
    [InlineData("http://models.example.test/v1/chat/completions")]
    [InlineData("https://models.example.test:9443/v1/chat/completions")]
    [InlineData("https://127.0.0.1/v1/chat/completions")]
    [InlineData("https://user@models.example.test/v1/chat/completions")]
    [InlineData("https://models.example.test/v1/chat/completions?a=1")]
    [InlineData("https://models.example.test/v1/models")]
    public async Task Unapproved_endpoint_shape_is_rejected_before_secrets(string url)
    {
        using var handler = new TestHandler();
        using var http = new HttpClient(handler);
        var secrets = new SecretProvider();
        var pilot = new OpenAiCompatibleAdvisoryPilot(http, secrets);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pilot.RunAsync(Scope(), Connection() with { CompletionUri = new Uri(url) }, CancellationToken.None));

        Assert.Empty(handler.Calls);
        Assert.Equal(0, secrets.Reads);
    }

    [Fact]
    public void Handler_uses_guarded_dns_and_socket_without_proxy_redirects_or_cookie_state()
    {
        using SocketsHttpHandler handler = OpenAiCompatibleAdvisoryPilot.CreateHttpHandler();

        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
        Assert.False(handler.UseProxy);
        Assert.NotNull(handler.ConnectCallback);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_reclassified_as_provider_failure()
    {
        using var handler = new TestHandler();
        using var http = new HttpClient(handler);
        using var cancelled = new CancellationTokenSource();
        var pilot = new OpenAiCompatibleAdvisoryPilot(http, new SecretProvider());
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            pilot.RunAsync(Scope(), Connection(), cancelled.Token));
        Assert.Empty(handler.Calls);
    }

    private static OpenAiCompatiblePilotConnection Connection() =>
        new(Tenant, Workspace, Endpoint, "pilot-model", "vault-reference");

    private static ScopeContext Scope() => new() { TenantId = Tenant, WorkspaceId = Workspace };

    private sealed class SecretProvider : ISecretProvider
    {
        public int Reads { get; private set; }

        public Task<string?> GetSecretAsync(string secretName, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Assert.Equal("vault-reference", secretName);
            Reads++;
            return Task.FromResult<string?>("test-credential");
        }
    }

    private sealed class TestHandler : HttpMessageHandler
    {
        public List<string> Calls { get; } = [];
        public string? Behavior { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(Endpoint, request.RequestUri);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-credential", request.Headers.Authorization?.Parameter);
            using JsonDocument input = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            Assert.Equal("pilot-model", input.RootElement.GetProperty("model").GetString());
            JsonElement format = input.RootElement.GetProperty("response_format");
            Assert.Equal("json_schema", format.GetProperty("type").GetString());
            JsonElement schema = format.GetProperty("json_schema");
            Assert.True(schema.GetProperty("strict").GetBoolean());
            string name = schema.GetProperty("name").GetString()!;
            Calls.Add(name);

            bool isProbe = name == "structured_probe";

            if (!isProbe)
            {
                Assert.Contains("fictional", input.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());

                if (Behavior == "advisory-error")
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

                if (Behavior == "advisory-redirect")
                    return new HttpResponseMessage(HttpStatusCode.TemporaryRedirect);
            }

            if (Behavior == "large-response")
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string('x', 32769)) };

            string challenge = isProbe
                ? schema.GetProperty("schema").GetProperty("properties").GetProperty("challenge").GetProperty("enum")[0].GetString()!
                : "";
            string reply = isProbe
                ? JsonSerializer.Serialize(new { challenge = Behavior == "ignore-schema" ? "wrong" : challenge })
                : """{"summary":"Review backup coverage."}""";

            if (Behavior == "extra-field")
                reply = JsonSerializer.Serialize(new { challenge, extra = true });

            if (Behavior == "duplicate-field")
                reply = """{"challenge":"one","challenge":"two"}""";
            var envelope = new
            {
                choices = new[] { new { finish_reason = "stop", message = new { content = reply, refusal = Behavior == "refusal" ? "refused" : null } } },
                usage = Behavior == "missing-usage" ? null : new { prompt_tokens = 7, completion_tokens = 3 },
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(envelope)) };
        }
    }
}
