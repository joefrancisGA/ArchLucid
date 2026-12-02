namespace ArchLucid.AgentRuntime;

/// <summary>A customer completion connection and its same-connection, no-Polly schema repair path.</summary>
public sealed class TenantAzureOpenAiCompletionRoute(
    IAgentStreamingCompletionClient primary,
    IAgentCompletionClient schemaRemediationClient,
    string providerConnectionId,
    IDisposable? ownedClient = null) : IAgentStreamingCompletionClient, IDisposable
{
    private readonly IAgentStreamingCompletionClient _primary = primary;
    private int _disposed;

    public IAgentCompletionClient SchemaRemediationClient { get; } = schemaRemediationClient;

    public string ProviderConnectionId { get; } = providerConnectionId;

    public LlmProviderDescriptor Descriptor => _primary.Descriptor;

    public Task<string> CompleteJsonAsync(
        string systemPrompt, string userPrompt, int? maxTokens = null, float? temperature = null,
        CancellationToken cancellationToken = default) =>
        _primary.CompleteJsonAsync(systemPrompt, userPrompt, maxTokens, temperature, cancellationToken);

    public IAsyncEnumerable<string> StreamJsonAsync(
        string systemPrompt, string userPrompt, int? maxTokens = null, float? temperature = null,
        CancellationToken cancellationToken = default) =>
        _primary.StreamJsonAsync(systemPrompt, userPrompt, maxTokens, temperature, cancellationToken);

    // The repair wrapper borrows the same inner pipeline; dispose the primary owner only.
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        if (ownedClient is not null)
            ownedClient.Dispose();
        else
            AgentCompletionClientLifecycle.DisposeIfDisposable(_primary);
    }
}
