using System.Diagnostics;
using System.Text;

using ArchLucid.Core.Diagnostics;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

/// <summary>Test-only guard and metadata capture over the existing non-streaming provider.</summary>
internal sealed class PromptAbCompletion(
    IAgentCompletionClient inner, PromptAbCompletion.Budget budget, string? expectedUserSha = null,
    string? expectedSystemSha = null) : IAgentCompletionClient
{
    internal const int OutputTokenLimit = 4096;
    private const int MaxInputBytesPerCall = 48 * 1024;
    private const int MaxTotalInputBytes = 384 * 1024;

    internal sealed class Budget
    {
        internal int Calls { get; private set; }
        internal int InputBytes { get; private set; }
        internal bool ModelPinFailed { get; set; }

        internal void Reserve(int inputBytes)
        {
            if (ModelPinFailed || Calls >= PromptAbPlan.MaxPairs * 2 || inputBytes > MaxInputBytesPerCall
                || inputBytes > MaxTotalInputBytes - InputBytes)
                throw new InvalidOperationException("Prompt A/B budget exhausted or provider model pin failed.");

            Calls++;
            InputBytes += inputBytes;
        }
    }

    internal sealed record Usage(
        string? Deployment, string? ModelId, int? InputTokens, int? OutputTokens, double? LatencyMs = null);

    internal string? SystemSha { get; private set; }
    internal string? UserSha { get; private set; }
    internal Usage? Observed { get; private set; }
    public LlmProviderDescriptor Descriptor => inner.Descriptor;

    public async Task<string> CompleteJsonAsync(
        string systemPrompt,
        string userPrompt,
        int? maxTokens = null,
        float? temperature = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (UserSha is not null || (maxTokens is not null && maxTokens != OutputTokenLimit) || temperature is not null)
            throw new InvalidOperationException("Use one completion per arm at the pinned request settings.");

        string userSha = PromptAbHashes.Text(userPrompt);
        string systemSha = PromptAbHashes.Text(systemPrompt);
        if (expectedUserSha is not null && !string.Equals(userSha, expectedUserSha, StringComparison.Ordinal))
            throw new InvalidOperationException("The second arm did not render identical user input.");
        if (expectedSystemSha is not null && !string.Equals(systemSha, expectedSystemSha, StringComparison.Ordinal))
            throw new InvalidOperationException("The second model arm did not render an identical system prompt.");

        budget.Reserve(checked(Encoding.UTF8.GetByteCount(systemPrompt) + Encoding.UTF8.GetByteCount(userPrompt)));
        UserSha = userSha;
        SystemSha = systemSha;

        // Observe only the direct child of this call. Do not enable prompt/response span capture.
        using Activity scope = new Activity("tb687.prompt-arm").SetIdFormat(ActivityIdFormat.W3C).Start();
        using ActivityListener listener = new()
        {
            // Use the name directly so registering a listener cannot recursively initialize the activity sources.
            ShouldListenTo = source => source.Name == ArchLucidMeterNames.AgentLlmCompletionActivitySource,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.ParentSpanId == scope.SpanId && activity.OperationName == "gen_ai.chat.completion")
                {
                    Observed = new Usage(
                        activity.GetTagItem("gen_ai.request.model") as string,
                        activity.GetTagItem("gen_ai.response.model") as string,
                        activity.GetTagItem("gen_ai.usage.input_tokens") as int?,
                        activity.GetTagItem("gen_ai.usage.output_tokens") as int?,
                        activity.GetTagItem("gen_ai.completion.latency_ms") as double?);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        return await inner.CompleteJsonAsync(systemPrompt, userPrompt, OutputTokenLimit,
            temperature: null, cancellationToken: cancellationToken);
    }
}
