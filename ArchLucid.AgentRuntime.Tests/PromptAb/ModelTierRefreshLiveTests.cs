using System.Text.Json;

using ArchLucid.AgentRuntime.Tests.DriftDetection;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

[Trait("Category", "Integration")]
[Trait("Category", "Slow")]
[Trait("Suite", "ModelTierRefreshLive")]
public sealed class ModelTierRefreshLiveTests
{
    [SkippableFact]
    public async Task Run_one_named_tier_on_two_test_deployments()
    {
        string? planPath = Environment.GetEnvironmentVariable("ARCHLUCID_MODEL_TIER_REFRESH_PLAN");
        Skip.If(string.IsNullOrWhiteSpace(planPath), "No explicitly selected TB-688 plan.");
        Assert.True(GoldenCohortRealModeGate.CanRunRealModeDrift(), "Configure the test Azure endpoint and key.");
        string? reportDir = Environment.GetEnvironmentVariable("ARCHLUCID_MODEL_TIER_REFRESH_REPORT_DIRECTORY");
        Assert.False(string.IsNullOrWhiteSpace(reportDir), "Set a local report output directory.");

        var (plan, planSha) = ModelTierRefreshPlan.Read(planPath!);
        string cohortPath = Path.Combine(AppContext.BaseDirectory, "golden-cohort", "cohort.json");
        string floorsPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Regression", "prompt_regression_baseline.json");
        GoldenCohortDocument cohort = GoldenCohortDocument.Load(cohortPath);
        byte[] floors = await File.ReadAllBytesAsync(floorsPath);
        string cohortSha = PromptAbHashes.Bytes(await File.ReadAllBytesAsync(cohortPath));

        Directory.CreateDirectory(reportDir!);
        string target = Path.Combine(reportDir!, "model-tier-refresh-" + planSha[..16] + ".json");
        await using FileStream output = new(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read);

        using AzureOpenAiCompletionClient incumbent = CreateClient(plan.Incumbent.Deployment);
        using AzureOpenAiCompletionClient challenger = CreateClient(plan.Challenger.Deployment);
        using CancellationTokenSource deadline = new(TimeSpan.FromMinutes(6));
        ModelTierRefreshReport report = await ModelTierRefreshReport.RunAsync(plan, cohort, floors, planSha, cohortSha,
            incumbent, challenger, "live-test-deployments", deadline.Token);
        await JsonSerializer.SerializeAsync(output, report, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
        Assert.True(report.Agents.All(agent => agent.Cases.All(pair => pair.Status != "incomparable")),
            "The plan did not produce a complete matched cohort. See the report for incomplete execution.");
    }

    private static AzureOpenAiCompletionClient CreateClient(string deployment) => new(
        Environment.GetEnvironmentVariable("ARCHLUCID_REAL_AOAI_TEST_ENDPOINT")!.Trim(),
        Environment.GetEnvironmentVariable("ARCHLUCID_REAL_AOAI_TEST_KEY")!.Trim(),
        deployment, PromptAbCompletion.OutputTokenLimit, networkTimeout: TimeSpan.FromSeconds(30));
}
