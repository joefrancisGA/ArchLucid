using System.Text;
using System.Text.Json;

using ArchLucid.Retrieval.FineTuning.Models;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Retrieval.FineTuning.Orchestration;

/// <summary>Submits fine-tuning jobs to Azure OpenAI REST API (TB-594 Phase 2).</summary>
public sealed class AzureOpenAiFineTuningJobOrchestrator(
    IOptionsMonitor<FineTuningOptions> options,
    ILogger<AzureOpenAiFineTuningJobOrchestrator> logger) : IFineTuningJobOrchestrator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IOptionsMonitor<FineTuningOptions> _options =
        options ?? throw new ArgumentNullException(nameof(options));

    private readonly ILogger<AzureOpenAiFineTuningJobOrchestrator> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    /// <remarks>Azure OpenAI fine-tuning REST submission is not wired yet; do not report ready for job orchestration.</remarks>
    public bool IsConfigured => false;

    /// <inheritdoc />
    public Task<FineTunedModelRegistryEntry> SubmitJobAsync(
        Guid tenantId,
        IReadOnlyList<FineTuningTrainingRecord> trainingRecords,
        string baseModel,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "Azure OpenAI fine-tuning orchestrator is not configured.");
        }

        ArgumentNullException.ThrowIfNull(trainingRecords);

        if (trainingRecords.Count == 0)
            throw new ArgumentException("Training records are required.", nameof(trainingRecords));

        _ = tenantId;
        _ = baseModel;
        _ = cancellationToken;

        throw new InvalidOperationException(
            "Azure OpenAI fine-tuning job submission is not implemented.");
    }

    /// <summary>Serializes training records to Azure OpenAI JSONL fine-tuning format.</summary>
    public static string SerializeTrainingJsonl(IReadOnlyList<FineTuningTrainingRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        StringBuilder builder = new();

        foreach (FineTuningTrainingRecord record in records)
        {
            object line = new
            {
                messages = new object[]
                {
                    new { role = "system", content = record.SystemPrompt },
                    new { role = "user", content = record.UserPrompt },
                    new { role = "assistant", content = record.AssistantCompletion },
                },
            };

            builder.AppendLine(JsonSerializer.Serialize(line, JsonOptions));
        }

        return builder.ToString();
    }
}
