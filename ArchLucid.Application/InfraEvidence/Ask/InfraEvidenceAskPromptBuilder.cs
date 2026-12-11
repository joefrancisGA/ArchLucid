using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.Ask;

internal static class InfraEvidenceAskPromptBuilder
{
    public const string SimulatorLabel =
        "SIMULATOR — deterministic template grounded on cited structured rows only.";

    private const string SystemPrompt =
        "You are an enterprise cloud architect answering questions from structured infrastructure-evidence rows. "
        + "Use ONLY the provided evidence lines. Do not invent Azure resource ids, change ids, or finding ids. "
        + "The citation IDs are record references, not measurement origins. "
        + "Do not call agreement across citation IDs independent verification or use citation count to increase confidence. "
        + "Return ONLY JSON: {\"answer\":\"...\",\"citationIds\":[\"kind:id\",...],"
        + "\"viewPlan\":{\"mermaidMode\":\"executive|network|identity|dataFlow|dataArchitecture|full|resourceGroup|dependencyNeighborhood\","
        + "\"resourceGroupName\":null,\"seedNodeId\":null,\"snapshotId\":null,\"cloudResourceId\":null,"
        + "\"fitTargetNodeId\":null,\"honestyLabel\":\"Proposed view — existing diagram modes only\"}} "
        + "where citationIds must be chosen from the allowedCitationIds list and viewPlan is optional for DiagramView topics.";

    public static string BuildSystemPrompt() => SystemPrompt;

    public static string BuildSystemPrompt(string topicKind)
    {
        if (!string.Equals(topicKind, InfraEvidenceAskTopicKinds.RankedPath, StringComparison.Ordinal))
            return SystemPrompt;

        return SystemPrompt + " For RankedPath topics, use only the provided evidence lines. "
            + "Choose citationIds only from allowedCitationIds. "
            + "Do not return a new composite sort. "
            + "Do not return a numeric likelihood or probability.";
    }

    public static string BuildUserPrompt(string question, string topicKind, InfraEvidenceAskEvidenceBundle bundle)
    {
        StringBuilder builder = new();
        builder.AppendLine($"topicKind={topicKind}");
        builder.AppendLine($"question={question.Trim()}");
        builder.AppendLine("allowedMermaidModes:");

        foreach (string mode in DiagramViewPlanValidator.AllowedMermaidModes)
            builder.AppendLine($"  {mode}");

        builder.AppendLine("allowedCitationIds:");

        foreach (InfraEvidenceAskCitation citation in bundle.Citations)
            builder.AppendLine($"  {FormatCitationKey(citation)} ({FormatCitationLabelForPrompt(citation)})");

        builder.AppendLine("evidenceRows:");

        foreach (string line in bundle.EvidenceLines)
            builder.AppendLine($"  {line}");

        string bundleCapLine = FormatBundleCitationCapLine(bundle);

        if (bundleCapLine.Length > 0)
            builder.AppendLine(bundleCapLine);

        if (string.Equals(topicKind, InfraEvidenceAskTopicKinds.RankedPath, StringComparison.Ordinal))
        {
            builder.AppendLine("For this RankedPath answer, use only the provided evidence lines.");
            builder.AppendLine("Choose citationIds only from allowedCitationIds.");
            builder.AppendLine("Do not return a new composite sort.");
            builder.AppendLine("Do not return a numeric likelihood or probability.");
        }

        return builder.ToString();
    }

    internal static string FormatBundleCitationCapLine(InfraEvidenceAskEvidenceBundle bundle)
    {
        if (bundle.Citations.Count < AskEvidenceRowCap)
            return string.Empty;

        return $"bundleCitationCap={AskEvidenceRowCap} additional structured rows may exist beyond this ask bundle cap.";
    }

    internal const int AskEvidenceRowCap = 50;

    public static string BuildSimulatorAnswer(string question, InfraEvidenceAskEvidenceBundle bundle)
    {
        if (bundle.Citations.Count == 0)
            return "Insufficient structured evidence is available to answer this question.";

        const int MaxCitedInSummary = 5;
        IReadOnlyList<InfraEvidenceAskCitation> citedRows = SelectSimulatorCitations(bundle);
        string cited = string.Join(", ", citedRows.Select(FormatCitationKey));
        int omitted = bundle.Citations.Count - citedRows.Count;
        string omissionNote = omitted > 0
            ? $" This summary cites the first {MaxCitedInSummary} citation ids; {omitted} additional citation id(s) were omitted from the grounded list."
            : string.Empty;

        return $"Based on {bundle.Citations.Count} structured evidence row(s), the answer to \"{question.Trim()}\" "
            + $"is grounded on: {cited}.{omissionNote} No ARM resources were invented beyond cited rows.";
    }

    public static IReadOnlyList<InfraEvidenceAskCitation> SelectSimulatorCitations(InfraEvidenceAskEvidenceBundle bundle)
        => bundle.Citations.Take(5).ToList();

    public static DiagramViewPlan? BuildSimulatorViewPlan(
        string question,
        InfraEvidenceAskRequest request,
        InfraEvidenceAskEvidenceBundle bundle)
    {
        if (bundle.TopicKind != InfraEvidenceAskTopicKinds.DiagramView)
            return null;

        string normalizedQuestion = question.Trim();
        HashSet<string> allowedSeeds = DiagramViewPlanValidator.ExtractAllowedSeedNodeIds(bundle);
        HashSet<string> outlineLabels = ExtractOutlineLabels(bundle);

        DiagramViewPlan plan = new()
        {
            SnapshotId = request.SnapshotId,
            CloudResourceId = request.CloudResourceId,
            HonestyLabel = DiagramViewPlanValidator.DefaultHonestyLabel,
        };

        if (ContainsAny(normalizedQuestion, "identity"))
            plan.MermaidMode = "identity";
        else if (ContainsAny(normalizedQuestion, "data flow", "dataflow"))
            plan.MermaidMode = "dataFlow";
        else if (ContainsAny(normalizedQuestion, "data architecture", "data store", "database", "data"))
            plan.MermaidMode = "dataArchitecture";
        else if (ContainsAny(normalizedQuestion, "executive"))
            plan.MermaidMode = "executive";
        else if (ContainsAny(normalizedQuestion, "peering", "vnet", "network"))
            plan.MermaidMode = "network";
        else if (ContainsAny(normalizedQuestion, "resource group", "resourcegroup"))
        {
            plan.MermaidMode = "resourceGroup";
            plan.ResourceGroupName = ResolveResourceGroupNameFromEvidence(bundle);
        }
        else if (ContainsAny(normalizedQuestion, "path from", "path between"))
        {
            List<string> pathEndpoints = ResolveSeedsFromQuestion(normalizedQuestion, allowedSeeds, outlineLabels);

            if (pathEndpoints.Count != 2)
                return null;

            plan.MermaidMode = "network";
            plan.PathFromNodeId = pathEndpoints[0];
            plan.PathToNodeId = pathEndpoints[1];
            plan.FitTargetNodeId = pathEndpoints[0];
        }
        else if (ContainsAny(normalizedQuestion, "how does", "how do", "reach"))
        {
            List<string> pathEndpoints = ResolveSeedsFromQuestion(normalizedQuestion, allowedSeeds, outlineLabels);

            if (pathEndpoints.Count == 2)
            {
                plan.MermaidMode = "network";
                plan.PathFromNodeId = pathEndpoints[0];
                plan.PathToNodeId = pathEndpoints[1];
                plan.FitTargetNodeId = pathEndpoints[0];
            }
            else
            {
                string? matchedSeed = ResolveSeedFromQuestion(normalizedQuestion, allowedSeeds, outlineLabels);

                if (matchedSeed is null)
                    return null;

                plan.MermaidMode = "dependencyNeighborhood";
                plan.SeedNodeId = matchedSeed;
                plan.FitTargetNodeId = matchedSeed;
            }
        }
        else if (ContainsAny(normalizedQuestion, "connect"))
        {
            string? matchedSeed = ResolveSeedFromQuestion(normalizedQuestion, allowedSeeds, outlineLabels);

            if (matchedSeed is null)
                return null;

            plan.MermaidMode = "dependencyNeighborhood";
            plan.SeedNodeId = matchedSeed;
            plan.FitTargetNodeId = matchedSeed;
        }
        else if (ContainsAny(normalizedQuestion, "neighborhood of", "focus on"))
        {
            string? matchedSeed = ResolveSeedFromQuestion(normalizedQuestion, allowedSeeds, outlineLabels);

            if (matchedSeed is null)
                return null;

            plan.MermaidMode = "dependencyNeighborhood";
            plan.SeedNodeId = matchedSeed;
            plan.FitTargetNodeId = matchedSeed;
        }
        else if (ContainsAny(normalizedQuestion, "full"))
            plan.MermaidMode = "full";
        else
            return null;

        if (!DiagramViewPlanValidator.TryValidate(plan, allowedSeeds, out _))
            return null;

        return plan;
    }

    public static bool TryParseLlmResponse(
        string llmJson,
        InfraEvidenceAskEvidenceBundle bundle,
        out string answer,
        out IReadOnlyList<InfraEvidenceAskCitation> citations,
        out DiagramViewPlan? viewPlan)
    {
        answer = string.Empty;
        citations = [];
        viewPlan = null;

        try
        {
            InfraEvidenceAskLlmResponse? parsed =
                JsonSerializer.Deserialize<InfraEvidenceAskLlmResponse>(llmJson, JsonOptions);

            if (parsed is null || string.IsNullOrWhiteSpace(parsed.Answer))
                return false;

            answer = parsed.Answer.Trim();
            HashSet<string> allowed = bundle.Citations.Select(FormatCitationKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            bool isRankedPath = string.Equals(
                bundle.TopicKind,
                InfraEvidenceAskTopicKinds.RankedPath,
                StringComparison.Ordinal);

            if (isRankedPath
                && (parsed.CitationIds is null
                    || parsed.CitationIds.Count == 0
                    || parsed.CitationIds.Any(citationId => !allowed.Contains(citationId))))
            {
                return false;
            }

            List<InfraEvidenceAskCitation> selected = [];

            foreach (string citationId in parsed.CitationIds ?? [])
            {
                if (!allowed.Contains(citationId))
                    continue;

                InfraEvidenceAskCitation? match = bundle.Citations.FirstOrDefault(
                    citation => string.Equals(FormatCitationKey(citation), citationId, StringComparison.OrdinalIgnoreCase));

                if (match is not null)
                    selected.Add(match);
            }

            citations = selected;

            if (parsed.ViewPlan is not null && !isRankedPath)
            {
                viewPlan = new DiagramViewPlan
                {
                    MermaidMode = parsed.ViewPlan.MermaidMode ?? string.Empty,
                    ResourceGroupName = parsed.ViewPlan.ResourceGroupName,
                    SeedNodeId = parsed.ViewPlan.SeedNodeId,
                    SnapshotId = parsed.ViewPlan.SnapshotId,
                    CloudResourceId = parsed.ViewPlan.CloudResourceId,
                    FitTargetNodeId = parsed.ViewPlan.FitTargetNodeId,
                    PathFromNodeId = parsed.ViewPlan.PathFromNodeId,
                    PathToNodeId = parsed.ViewPlan.PathToNodeId,
                    HonestyLabel = string.IsNullOrWhiteSpace(parsed.ViewPlan.HonestyLabel)
                        ? DiagramViewPlanValidator.DefaultHonestyLabel
                        : parsed.ViewPlan.HonestyLabel.Trim(),
                };
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string FormatCitationKey(InfraEvidenceAskCitation citation)
        => $"{citation.Kind}:{citation.Id}";

    internal static string FormatCitationLabelForPrompt(InfraEvidenceAskCitation citation)
    {
        if (!string.IsNullOrWhiteSpace(citation.Label))
            return citation.Label.Trim();

        return citation.Kind switch
        {
            InfraEvidenceAskCitationKinds.FindingId => InfraEvidenceAskCitationHonestyCopy.FindingTitleNotStored,
            InfraEvidenceAskCitationKinds.RemediationInstanceId or InfraEvidenceAskCitationKinds.PatternKey =>
                InfraEvidenceAskCitationHonestyCopy.RemediationPatternKeyNotStored,
            InfraEvidenceAskCitationKinds.ChangeId => InfraEvidenceAskCitationHonestyCopy.ChangeTypeNotStored,
            InfraEvidenceAskCitationKinds.DiagramCorrespondenceId =>
                InfraEvidenceAskCitationHonestyCopy.DiagramNodeLabelNotStored,
            _ => InfraEvidenceAskCitationHonestyCopy.CorrespondenceIdNotStored,
        };
    }

    private static HashSet<string> ExtractOutlineLabels(InfraEvidenceAskEvidenceBundle bundle)
    {
        HashSet<string> labels = new(StringComparer.OrdinalIgnoreCase);

        foreach (InfraEvidenceAskCitation citation in bundle.Citations)
        {
            if (!string.IsNullOrWhiteSpace(citation.Label))
                labels.Add(citation.Label.Trim());
        }

        return labels;
    }

    private static string? ResolveResourceGroupNameFromEvidence(InfraEvidenceAskEvidenceBundle bundle)
    {
        foreach (string line in bundle.EvidenceLines)
        {
            if (!line.StartsWith("resourceGroupName=", StringComparison.Ordinal))
                continue;

            string name = line["resourceGroupName=".Length..].Trim();

            if (name.Length > 0)
                return name;
        }

        return null;
    }

    private static string? ResolveSeedFromQuestion(
        string question,
        IReadOnlySet<string> allowedSeeds,
        IReadOnlySet<string> outlineLabels)
    {
        foreach (string seed in allowedSeeds)
        {
            if (question.Contains(seed, StringComparison.OrdinalIgnoreCase))
                return seed;
        }

        foreach (string label in outlineLabels)
        {
            if (label.Length < 3)
                continue;

            if (question.Contains(label, StringComparison.OrdinalIgnoreCase))
            {
                if (allowedSeeds.Contains(label))
                    return label;
            }
        }

        return null;
    }

    private static bool ContainsAny(string question, params string[] needles)
    {
        foreach (string needle in needles)
        {
            if (question.Contains(needle, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private sealed class InfraEvidenceAskLlmResponse
    {
        public string Answer
        {
            get;
            set;
        } = string.Empty;

        public List<string>? CitationIds
        {
            get;
            set;
        } = [];

        public InfraEvidenceAskLlmViewPlanResponse? ViewPlan
        {
            get;
            set;
        }
    }

    private sealed class InfraEvidenceAskLlmViewPlanResponse
    {
        public string? MermaidMode
        {
            get;
            set;
        }

        public string? ResourceGroupName
        {
            get;
            set;
        }

        public string? SeedNodeId
        {
            get;
            set;
        }

        public Guid? SnapshotId
        {
            get;
            set;
        }

        public Guid? CloudResourceId
        {
            get;
            set;
        }

        public string? FitTargetNodeId
        {
            get;
            set;
        }

        public string? PathFromNodeId
        {
            get;
            set;
        }

        public string? PathToNodeId
        {
            get;
            set;
        }

        public string? HonestyLabel
        {
            get;
            set;
        }
    }

    private static List<string> ResolveSeedsFromQuestion(
        string question,
        IReadOnlySet<string> allowedSeeds,
        IReadOnlySet<string> outlineLabels)
    {
        List<string> matches = [];

        foreach (string seed in allowedSeeds.ToList().OrderByDescending(seed => seed.Length))
        {
            if (question.Contains(seed, StringComparison.OrdinalIgnoreCase))
                matches.Add(seed);
        }

        foreach (string label in outlineLabels.ToList().OrderByDescending(label => label.Length))
        {
            if (label.Length < 3)
                continue;

            if (!question.Contains(label, StringComparison.OrdinalIgnoreCase))
                continue;

            if (allowedSeeds.Contains(label))
                matches.Add(label);
        }

        return matches.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
