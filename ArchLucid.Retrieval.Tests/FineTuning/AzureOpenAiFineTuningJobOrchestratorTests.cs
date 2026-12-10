using ArchLucid.Retrieval.FineTuning;
using ArchLucid.Retrieval.FineTuning.Models;
using ArchLucid.Retrieval.FineTuning.Orchestration;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Retrieval.Tests.FineTuning;

[Trait("Category", "Unit")]
public sealed class AzureOpenAiFineTuningJobOrchestratorTests
{
    [Fact]
    public void IsConfigured_is_false_until_azure_job_submission_is_implemented()
    {
        FixedValueOptionsMonitor<FineTuningOptions> options = new(new FineTuningOptions
        {
            Enabled = true,
            BaseModelDeploymentName = "gpt-4o-mini",
        });

        AzureOpenAiFineTuningJobOrchestrator sut =
            new(options, NullLogger<AzureOpenAiFineTuningJobOrchestrator>.Instance);

        sut.IsConfigured.Should().BeFalse();
    }

    [Fact]
    public async Task SubmitJobAsync_throws_when_not_configured()
    {
        FixedValueOptionsMonitor<FineTuningOptions> options = new(new FineTuningOptions
        {
            Enabled = true,
            BaseModelDeploymentName = "gpt-4o-mini",
        });

        AzureOpenAiFineTuningJobOrchestrator sut =
            new(options, NullLogger<AzureOpenAiFineTuningJobOrchestrator>.Instance);

        string trainingJsonl = AzureOpenAiFineTuningJobOrchestrator.SerializeTrainingJsonl(
        [
            new FineTuningTrainingRecord { SystemPrompt = "system", UserPrompt = "user", AssistantCompletion = "assistant" },
        ]);

        Func<Task<FineTunedModelRegistryEntry>> act = () => sut.SubmitJobAsync(
            Guid.NewGuid(),
            trainingJsonl,
            "gpt-4o-mini",
            CancellationToken.None);

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*not configured*");
    }

    [Fact]
    public void SerializeTrainingJsonl_emits_one_json_object_per_record()
    {
        string jsonl = AzureOpenAiFineTuningJobOrchestrator.SerializeTrainingJsonl(
        [
            new FineTuningTrainingRecord
            {
                SystemPrompt = "sys",
                UserPrompt = "user",
                AssistantCompletion = "assistant",
            },
        ]);

        string[] lines = jsonl.TrimEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);

        lines.Should().ContainSingle();
        lines[0].Should().Contain("\"role\":\"system\"");
        lines[0].Should().Contain("sys");
    }
}