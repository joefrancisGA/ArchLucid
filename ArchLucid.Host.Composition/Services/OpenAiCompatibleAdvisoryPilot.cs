using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Core.Http;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Secrets;
using ArchLucid.Core.Security;

namespace ArchLucid.Host.Composition.Services;

// Trusted, operator-provisioned metadata. Never bind this record from an HTTP request.
internal sealed record OpenAiCompatiblePilotConnection(
    Guid TenantId, Guid WorkspaceId, Uri CompletionUri, string Model, string SecretReference);

internal sealed record OpenAiCompatiblePilotResult(
    string Summary, int PromptTokens, int CompletionTokens, string EvaluationStatus);

/// <summary>
/// Unexposed TB-873 pilot. A synthetic probe and one synthetic advisory scenario only.
/// No caller-supplied prompt, customer evidence, engine selection, or fallback client.
/// </summary>
internal sealed class OpenAiCompatibleAdvisoryPilot(HttpClient client, ISecretProvider secrets)
{
    private const int MaxResponseBytes = 32 * 1024;
    private const string AdvisoryPrompt =
        "Write one short advisory summary of this fictional situation: a demo service has only one documented backup. " +
        "Recommend reviewing backup coverage. Do not assert that any real environment was inspected.";

    internal static SocketsHttpHandler CreateHttpHandler()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectCallback = OutboundHttpsConnectGuard.RejectPrivateNetworkAndConnectAsync,
        };
        OutboundSocketsHttpHandlerSettings.Apply(handler, OutboundHttpSocketsHandlerProfile.LlmCompletion);
        return handler;
    }

    public async Task<OpenAiCompatiblePilotResult> RunAsync(
        ScopeContext scope, OpenAiCompatiblePilotConnection connection, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(connection);
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty ||
            scope.TenantId != connection.TenantId || scope.WorkspaceId != connection.WorkspaceId)
            throw new InvalidOperationException("The pilot connection is not in the authorized tenant and workspace.");

        ValidateConnection(connection);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        CancellationToken ct = deadline.Token;

        try
        {
            string? key = await secrets.GetSecretAsync(connection.SecretReference, ct).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(key) || key.Length > 4096 ||
                key.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.' or '~' or '+' or '/' or '=')))
                throw new InvalidOperationException("The pilot connection credential is missing or invalid.");

            string challenge = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            Response probe = await CompleteAsync(connection, key, "structured_probe",
                "Return the object required by the supplied response schema.", "challenge", challenge, ct)
                .ConfigureAwait(false);
            if (!string.Equals(probe.Value, challenge, StringComparison.Ordinal))
                throw new InvalidOperationException("The endpoint did not satisfy the strict structured-output probe.");

            Response advice = await CompleteAsync(connection, key, "advisory_summary",
                AdvisoryPrompt, "summary", null, ct).ConfigureAwait(false);
            return new OpenAiCompatiblePilotResult(advice.Value,
                probe.PromptTokens + advice.PromptTokens, probe.CompletionTokens + advice.CompletionTokens, "NotEvaluated");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("The pilot endpoint did not respond within the request budget.");
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("The pilot endpoint failed. No managed fallback was attempted.");
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("The pilot endpoint returned an incompatible structured response.");
        }
        catch (IOException)
        {
            throw new InvalidOperationException("The pilot endpoint response could not be read.");
        }
    }

    private static void ValidateConnection(OpenAiCompatiblePilotConnection connection)
    {
        Uri uri = connection.CompletionUri;
        if (uri is null || !uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps ||
            !uri.IsDefaultPort || uri.HostNameType != UriHostNameType.Dns ||
            EmbeddedCredentialUrlGuard.HasEmbeddedCredentials(uri) ||
            PrivateNetworkAddressGuard.IsForbiddenHostLiteral(uri.IdnHost.TrimEnd('.')) ||
            !uri.IdnHost.Contains('.') || uri.AbsolutePath != "/v1/chat/completions" ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            string.IsNullOrWhiteSpace(connection.Model) || connection.Model.Length > 128 ||
            string.IsNullOrWhiteSpace(connection.SecretReference))
            throw new InvalidOperationException("The pilot connection configuration is invalid.");
    }

    private async Task<Response> CompleteAsync(
        OpenAiCompatiblePilotConnection connection, string key, string schemaName,
        string prompt, string property, string? requiredValue, CancellationToken ct)
    {
        var propertySchema = new Dictionary<string, object>(StringComparer.Ordinal) { ["type"] = "string" };
        if (requiredValue is not null)
            propertySchema["enum"] = new[] { requiredValue };

        var payload = new
        {
            model = connection.Model,
            messages = new[] { new { role = "user", content = prompt } },
            max_completion_tokens = 128,
            stream = false,
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = schemaName,
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        properties = new Dictionary<string, object>(StringComparer.Ordinal) { [property] = propertySchema },
                        required = new[] { property },
                        additionalProperties = false,
                    },
                },
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, connection.CompletionUri)
        {
            Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(payload)),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength > MaxResponseBytes)
            throw new InvalidOperationException("The pilot endpoint rejected the request or exceeded the response budget.");

        await using Stream stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var buffer = new byte[MaxResponseBytes + 1];
        int count = await stream.ReadAtLeastAsync(buffer, buffer.Length, false, ct).ConfigureAwait(false);
        if (count > MaxResponseBytes)
            throw new InvalidOperationException("The pilot endpoint exceeded the response budget.");

        var options = new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 16 };
        using JsonDocument envelope = JsonDocument.Parse(buffer.AsMemory(0, count), options);
        JsonElement body = envelope.RootElement;
        if (body.ValueKind != JsonValueKind.Object ||
            !body.TryGetProperty("choices", out JsonElement choices) || choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() != 1 || choices[0].ValueKind != JsonValueKind.Object ||
            !choices[0].TryGetProperty("finish_reason", out JsonElement finish) ||
            finish.ValueKind != JsonValueKind.String || finish.GetString() != "stop" ||
            !choices[0].TryGetProperty("message", out JsonElement message) || message.ValueKind != JsonValueKind.Object ||
            (message.TryGetProperty("refusal", out JsonElement refusal) && refusal.ValueKind != JsonValueKind.Null) ||
            !message.TryGetProperty("content", out JsonElement content) || content.ValueKind != JsonValueKind.String ||
            !body.TryGetProperty("usage", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object)
            throw new JsonException();

        using JsonDocument structured = JsonDocument.Parse(content.GetString()!, options);
        JsonElement value = structured.RootElement;
        if (value.ValueKind != JsonValueKind.Object || value.EnumerateObject().Count() != 1 ||
            !value.TryGetProperty(property, out JsonElement field) || field.ValueKind != JsonValueKind.String ||
            field.GetString() is not { Length: > 0 and <= 600 } text ||
            string.IsNullOrWhiteSpace(text) || text.Any(char.IsControl))
            throw new JsonException();

        return new Response(text, ReadTokens(usage, "prompt_tokens"), ReadTokens(usage, "completion_tokens"));
    }

    private static int ReadTokens(JsonElement usage, string property)
    {
        if (!usage.TryGetProperty(property, out JsonElement field) || field.ValueKind != JsonValueKind.Number ||
            !field.TryGetInt32(out int count) || count is < 0 or > 1_000_000)
            throw new JsonException();

        return count;
    }

    private sealed record Response(string Value, int PromptTokens, int CompletionTokens);
}
