using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchLucid.Contracts.Findings;

/// <summary>Original review fields from a merge partition. These records are not authoritative findings.</summary>
public sealed record FindingMergeReviewCandidate(
    string FindingId,
    string Engine,
    FindingSeverity Severity,
    string Title,
    string Rationale,
    IReadOnlyList<string> Recommendations,
    IReadOnlyList<string> EvidenceReferences,
    IReadOnlyList<string> RelatedNodeIds)
{
    // Omit the extension when reading a legacy draft so its serialized evidence and receipt revision do not change.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FindingMergeReviewSourceContext? SourceContext { get; init; }
}

/// <summary>Original source classification and optional engine-declared package pin, not a verification of that package.</summary>
public sealed record FindingMergeReviewSourceContext(string FindingType, string Category, Guid? EvidencePackageId);

/// <summary>Bounded source evidence for human adjudication, never used to reconstruct an alternate finding.</summary>
public sealed record FindingMergeReviewEvidence(string PrimaryFindingId, IReadOnlyList<FindingMergeReviewCandidate> Candidates)
{
    public const string PropertyKey = "findingMerge.reviewEvidence.v1";
    public const string PrimaryIdPropertyKey = "findingMerge.primaryId";
    public const string ResolutionReceiptPropertyKey = "findingMerge.preSealReceipt.v1";
    public const string ConflictType = "FindingMergeConflict";
    public const string ResolvedType = "FindingMergeConflictResolved";
    public const string ConflictEngine = "finding-merge-conflict";
    public const string MarkerSuffix = " This row summarizes the merge conflict; it is not a stored finding from an engine.";

    public static string DescribeFailure(IEnumerable<string> engines, IEnumerable<string> ids)
    {
        string engineList = string.Join(", ", engines.Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal));
        string idList = string.Join(", ", ids.OrderBy(value => value, StringComparer.Ordinal));
        return $"Finding merge conflict on ADR 0063 key. EngineTypes=[{engineList}]; FindingIds=[{idList}]";
    }

    private const int MaxJsonLength = 49_152;

    public static FindingMergeReviewEvidence? Capture(Finding primary, IReadOnlyList<Finding> members)
    {
        if (members.Count is < 2 or > 8 || members.Any(member =>
            !IsReference(member.FindingId) || !IsReference(member.EngineType) ||
            member.Title.Length > 512 || member.Rationale.Length > 2048 ||
            !Fits(member.RecommendedActions) || !Fits(member.EvidenceRefs) || !Fits(member.RelatedNodeIds)))
            return null;

        var evidence = new FindingMergeReviewEvidence(primary.FindingId, members
            .OrderBy(member => member.EngineType, StringComparer.Ordinal)
            .ThenBy(member => member.FindingId, StringComparer.Ordinal)
            .Select(member => new FindingMergeReviewCandidate(member.FindingId, member.EngineType, member.Severity,
                member.Title, member.Rationale, member.RecommendedActions.ToArray(), member.EvidenceRefs.ToArray(),
                member.RelatedNodeIds.ToArray())
            {
                SourceContext = new(member.FindingType, member.Category, member.EvidencePackageId),
            })
            .ToArray());

        return evidence.IsValid() && evidence.ToJson().Length <= MaxJsonLength ? evidence : null;
    }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static FindingMergeReviewEvidence? Read(string? json)
    {
        if (json is not { Length: > 0 and <= MaxJsonLength })
            return null;

        try
        {
            var evidence = JsonSerializer.Deserialize<FindingMergeReviewEvidence>(json);
            return evidence?.IsValid() == true ? evidence : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool IsValid() =>
        IsReference(PrimaryFindingId) && Candidates is { Count: >= 2 and <= 8 }
        && Candidates.All(candidate => candidate is not null &&
            IsReference(candidate.FindingId) && IsReference(candidate.Engine) && Enum.IsDefined(candidate.Severity) &&
            candidate.Title is { Length: <= 512 } && candidate.Rationale is { Length: <= 2048 } &&
            Fits(candidate.Recommendations) && Fits(candidate.EvidenceReferences) && Fits(candidate.RelatedNodeIds))
        && (Candidates.All(candidate => candidate.SourceContext is null) ||
            Candidates.All(candidate => candidate.SourceContext is { FindingType.Length: <= 256, Category.Length: <= 256 } context &&
                context.EvidencePackageId != Guid.Empty))
        && Candidates.Select(candidate => candidate.FindingId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Candidates.Count
        && Candidates.Count(candidate => string.Equals(candidate.FindingId, PrimaryFindingId, StringComparison.Ordinal)) == 1;

    private static bool Fits(IReadOnlyList<string>? values) =>
        values is { Count: <= 12 } && values.All(value => value is { Length: <= 512 });

    private static bool IsReference(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 256;
}
