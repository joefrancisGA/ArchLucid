using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using ArchLucid.Contracts.Analysis;

namespace ArchLucid.Core.Analysis;

/// <summary>Separates explicit capability gaps, possible execution regressions and genuine evaluated evidence.</summary>
public static partial class CoverageEngineeringSignalPolicy
{
    public const string UnmappedDimension = "unmapped-resource";
    public const string Unsupported = "unsupported";
    public const string Evaluated = "evaluated";
    public const string Degraded = "degraded";
    public const string UnresolvedContradiction = "unresolved-contradiction";
    public const string ContradictionDimension = "evidence-contradiction";

    public static IReadOnlyList<CoverageEngineeringSignal> Create(
        string product, Guid assessmentId, DateTime observedUtc, ResourceAnalysisCoverageDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (product is not ("authority" or "securenow") || assessmentId == Guid.Empty ||
            detail.Schema != 1 || detail.EvidenceArtifactId == Guid.Empty || observedUtc == default)
            return [];

        return detail.Rows.SelectMany(row => Classify(product, assessmentId, observedUtc, detail.EvidenceArtifactId, row))
            .GroupBy(row => row.SubjectKey, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(row => Rank(row.Observation))
                .ThenByDescending(row => row.EngineRevision).ThenBy(row => row.Reason, StringComparer.Ordinal).First())
            .OrderBy(row => row.SubjectKey, StringComparer.Ordinal).ToArray();
    }

    public static bool ShouldEscalate(string observation, int? previouslyVerifiedRevision) =>
        observation is Unsupported or UnresolvedContradiction || (observation == Degraded && previouslyVerifiedRevision > 0);

    public static bool ValidSignalFamily(CoverageEngineeringSignal signal) =>
        signal.Dimension == ContradictionDimension
            ? signal.Observation == UnresolvedContradiction && signal.TriageSeverity is 2 or 3
                && signal.AssessmentId != Guid.Empty && signal.EvidenceArtifactId != Guid.Empty
            : signal.Observation != UnresolvedContradiction && signal.TriageSeverity is null;

    public static int Severity(string dimension, string observation, int? triageSeverity = null) =>
        dimension == ContradictionDimension && observation == UnresolvedContradiction && triageSeverity is 2 or 3
            ? triageSeverity.Value : observation == Degraded && dimension is ("data-protection" or "network-exposure-drift") ? 3
            : observation == Degraded ? 2 : 1;

    private static IEnumerable<CoverageEngineeringSignal> Classify(
        string product, Guid assessmentId, DateTime observedUtc, Guid evidenceId, ResourceAnalysisCoverageRow row)
    {
        if (row.ResourceType is not { Length: > 0 and <= 128 } || !ArmType().IsMatch(row.ResourceType))
            yield break;

        string? observation = row.State switch
        {
            "unsupported" when row.Reason == "capability_unsupported" => Unsupported,
            "evaluated_with_findings" or "evaluated_without_findings"
                when row.Reason == "verified_evaluation" && row.FindingCount >= 0 && row.EngineRevision > 0 => Evaluated,
            "failed" when row.Reason == "execution_failed" && row.EngineRevision > 0 => Degraded,
            "unknown" when row.Reason == "invalid_or_unbound_receipt" && row.EngineRevision > 0 => Degraded,
            _ => null,
        };

        if (observation is null)
            yield break;

        string providerType = row.ResourceType.ToLowerInvariant();
        string? dimension = row.Dimension;

        if (dimension is not null && !AnalyticalDimension().IsMatch(dimension))
            yield break;

        if (dimension is null && observation != Unsupported)
            yield break;

        yield return Signal(dimension ?? UnmappedDimension);

        // A verified new dimension can supply evidence for an earlier unmapped-type ticket,
        // but does not qualify all dimensions of that type as supported.

        if (observation == Evaluated && dimension is not (null or UnmappedDimension))
            yield return Signal(UnmappedDimension);

        CoverageEngineeringSignal Signal(string subjectDimension)
        {
            string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"coverage-engineering/v1\n{product}\n{providerType}\n{subjectDimension}")));
            return new(key, product, providerType, subjectDimension, observation == Evaluated ? dimension : null, observation, row.EngineRevision,
                row.Reason, assessmentId, evidenceId, observedUtc);
        }
    }

    private static int Rank(string observation) => observation switch
    {
        Unsupported => 3,
        Degraded => 2,
        Evaluated => 1,
        _ => 0,
    };

    [GeneratedRegex(@"\A[a-z][a-z0-9]{0,30}(?:\.[a-z][a-z0-9]{0,30})+/[a-z][a-z0-9]{0,39}(?:/[a-z][a-z0-9]{0,39}){0,4}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex ArmType();

    [GeneratedRegex(@"\A[a-z][a-z0-9-]{0,79}\z", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex AnalyticalDimension();
}
