using System.Text.Json;

using ArchLucid.AgentRuntime.Tests.DriftDetection;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

/// <summary>Explicitly selected operator evaluation. Never runs provider calls in regular PR or nightly CI.</summary>
[Trait("Category", "Integration")]
[Trait("Category", "Slow")]
[Trait("Suite", "PromptAbLive")]
public sealed class PromptAbLiveTests
{
    [SkippableFact]
    public async Task Run_a_bounded_prompt_variant_plan()
    {
        string? planPath = Environment.GetEnvironmentVariable("ARCHLUCID_PROMPT_AB_PLAN");
        Skip.If(string.IsNullOrWhiteSpace(planPath), "No explicitly selected TB-687 plan.");
        Assert.True(GoldenCohortRealModeGate.CanRunRealModeDrift(),
            "Set the existing test Azure OpenAI endpoint and key for this explicitly opted-in run.");
        string? deployment = Environment.GetEnvironmentVariable("ARCHLUCID_REAL_AOAI_TEST_DEPLOYMENT");
        string? reportDir = Environment.GetEnvironmentVariable("ARCHLUCID_PROMPT_AB_REPORT_DIRECTORY");
        Assert.False(string.IsNullOrWhiteSpace(deployment), "Set an explicit test deployment.");
        Assert.False(string.IsNullOrWhiteSpace(reportDir), "Set a local report output directory.");

        string cohortPath = Path.Combine(AppContext.BaseDirectory, "golden-cohort", "cohort.json");
        string floorsPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Regression", "prompt_regression_baseline.json");
        GoldenCohortDocument cohort = GoldenCohortDocument.Load(cohortPath);
        var (plan, planSha) = PromptAbPlan.Read(planPath!, cohort);
        Assert.Equal(plan.Deployment, deployment!.Trim());

        string target = Path.Combine(reportDir!, "prompt-ab-" + planSha[..16] + ".json");
        Directory.CreateDirectory(reportDir!);
        // Reserve a fresh file before spending testing quota. Refuse to overwrite earlier evidence.
        await using FileStream output = new(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using AzureOpenAiCompletionClient provider = new(
            Environment.GetEnvironmentVariable("ARCHLUCID_REAL_AOAI_TEST_ENDPOINT")!.Trim(),
            Environment.GetEnvironmentVariable("ARCHLUCID_REAL_AOAI_TEST_KEY")!.Trim(),
            plan.Deployment,
            PromptAbCompletion.OutputTokenLimit,
            networkTimeout: TimeSpan.FromSeconds(30));

        byte[] floors = await File.ReadAllBytesAsync(floorsPath);
        string cohortSha = PromptAbHashes.Bytes(await File.ReadAllBytesAsync(cohortPath));
        using CancellationTokenSource deadline = new(TimeSpan.FromMinutes(6));
        PromptAbReport report = await PromptAbRunner.RunAsync(plan, cohort, floors, planSha, cohortSha,
            provider, "live-test-deployment", deadline.Token);
        await JsonSerializer.SerializeAsync(output, report, new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
        });
        Assert.True(report.Experiments.All(experiment => experiment.Cases.All(pair => pair.Status != "incomparable")),
            "The plan did not produce a complete matched cohort. See the JSON report for incomplete execution.");
    }
}
