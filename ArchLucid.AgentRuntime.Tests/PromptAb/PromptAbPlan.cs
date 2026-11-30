using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal sealed record PromptAbPlan(
    int SchemaVersion,
    string Deployment,
    string ModelId,
    PromptAbPlan.Experiment[] Experiments,
    decimal? InputUsdPerMillion = null,
    decimal? OutputUsdPerMillion = null)
{
    internal const int MaxPairs = 12;
    private const int MaxPlanBytes = 512 * 1024;
    private const int MaxPromptBytes = 24 * 1024;

    internal sealed record Experiment(AgentType Agent, string BaselineKey, string CandidateKey,
        string CandidatePrompt, Case[] Cases, string? BaselinePrompt = null);

    internal sealed record Case(string Id, CriticalExpectation[]? CriticalExpectations = null);

    internal sealed record CriticalExpectation(string Id, string Category, string MessageContains, string EvidenceRef);

    internal static (PromptAbPlan Plan, string PlanSha256) Read(string path, GoldenCohortDocument cohort)
    {
        using FileStream stream = File.OpenRead(path);
        if (stream.Length is <= 0 or > MaxPlanBytes)
            throw new InvalidOperationException("Use a non-empty prompt A/B plan no larger than 512 KiB.");

        byte[] bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter<AgentType>(allowIntegerValues: false) },
        };
        PromptAbPlan plan = JsonSerializer.Deserialize<PromptAbPlan>(bytes, options)
            ?? throw new InvalidOperationException("Prompt A/B plan is missing.");
        plan.Validate(cohort);
        return (plan, PromptAbHashes.Bytes(bytes));
    }

    internal void Validate(GoldenCohortDocument cohort)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        if (SchemaVersion != 1 || !IsKey(Deployment) || !IsKey(ModelId)
            || Experiments is null || Experiments.Length is < 1 or > 4)
            throw new InvalidOperationException("Supply schemaVersion 1, a pinned deployment and model ID, and 1–4 agent experiments.");

        if ((InputUsdPerMillion is null) != (OutputUsdPerMillion is null)
            || InputUsdPerMillion is < 0 or > 1000
            || OutputUsdPerMillion is < 0 or > 1000)
            throw new InvalidOperationException("Specify both non-negative bounded token rates or neither.");

        HashSet<AgentType> agents = [];
        HashSet<string> approvedCases = cohort.Items.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        int caseCount = 0;
        foreach (Experiment experiment in Experiments)
        {
            if (experiment is null || !Enum.IsDefined(experiment.Agent) || !agents.Add(experiment.Agent)
                || !IsKey(experiment.BaselineKey) || !IsKey(experiment.CandidateKey)
                || string.Equals(experiment.BaselineKey, experiment.CandidateKey, StringComparison.Ordinal)
                || !ValidPrompt(experiment.CandidatePrompt)
                || (experiment.BaselinePrompt is not null && !ValidPrompt(experiment.BaselinePrompt))
                || experiment.Cases is null || experiment.Cases.Length is < 1 or > MaxPairs)
                throw new InvalidOperationException("Use one valid variant pair per agent and distinct variant keys.");

            caseCount += experiment.Cases.Length;
            if (caseCount > MaxPairs)
                throw new InvalidOperationException("At most 12 matched case/agent pairs may run per plan.");

            HashSet<string> seenCases = new(StringComparer.Ordinal);
            foreach (Case testCase in experiment.Cases)
            {
                if (testCase is null || !approvedCases.Contains(testCase.Id) || !seenCases.Add(testCase.Id))
                    throw new InvalidOperationException("Case IDs must be distinct per agent and come from the committed synthetic cohort.");

                CriticalExpectation[] expectations = testCase.CriticalExpectations ?? [];
                HashSet<string> expectedIds = new(StringComparer.Ordinal);
                if (expectations.Length > 8 || expectations.Any(item => item is null || !IsKey(item.Id)
                        || !expectedIds.Add(item.Id) || !IsBoundedText(item.Category, 64)
                        || !IsBoundedText(item.MessageContains, 160) || !IsBoundedText(item.EvidenceRef, 240)))
                    throw new InvalidOperationException("Critical expectations must have unique IDs, a category, a literal message fragment and an evidence reference.");
            }
        }
    }

    private static bool IsKey(string? value) =>
        value is { Length: > 0 and <= 96 }
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');

    private static bool IsBoundedText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength
        && string.Equals(value, value.Trim(), StringComparison.Ordinal);

    private static bool ValidPrompt(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Encoding.UTF8.GetByteCount(value) <= MaxPromptBytes;
}
