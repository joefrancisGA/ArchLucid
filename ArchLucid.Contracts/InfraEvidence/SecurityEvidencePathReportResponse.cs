using System.Text.Json.Serialization;

using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class SecurityEvidencePathReportResponse
{
    public Guid SnapshotId
    {
        get;
        init;
    }

    /// <summary>Scope-bound path analysis coverage, separate from inventory capture.</summary>
    public AnalysisCoverageSummary? AnalysisCoverage { get; init; }

    /// <summary>Advisory evidence for the exact retained assessment, not an exposure verdict.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SecurityEvidencePathReportContradiction? ContradictionReview { get; init; }

    private IReadOnlyList<SecurityEvidencePathRankSummaryResponse> vulnerableAttackPaths = [];

    public IReadOnlyList<SecurityEvidencePathRankSummaryResponse> VulnerableAttackPaths
    {
        get => vulnerableAttackPaths;
        init => vulnerableAttackPaths = ContractCollectionDefaults.CoalesceReadOnly(value);
    }

    private IReadOnlyList<SecurityEvidencePathReportUnevaluatedGroupResponse> unevaluatedGroups = [];

    public IReadOnlyList<SecurityEvidencePathReportUnevaluatedGroupResponse> UnevaluatedGroups
    {
        get => unevaluatedGroups;
        init => unevaluatedGroups = ContractCollectionDefaults.CoalesceReadOnly(value);
    }

    private IReadOnlyList<SecurityEvidencePathReportVerificationResponse> inventoryVerifications = [];

    /// <summary>Latest recorded inventory checks for reported vulnerable paths. Missing entries are unknown.</summary>
    public IReadOnlyList<SecurityEvidencePathReportVerificationResponse> InventoryVerifications
    {
        get => inventoryVerifications;
        init => inventoryVerifications = ContractCollectionDefaults.CoalesceReadOnly(value);
    }
}

public sealed record SecurityEvidencePathReportContradiction(
    Guid AssessmentId, Guid EvidenceArtifactId, Guid ResourceId, string Status,
    IReadOnlyList<SecurityEvidencePathReportContradictionObservation> Observations,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReviewCaseLink);

public sealed record SecurityEvidencePathReportContradictionObservation(
    string Value, string Source, string Provenance, string EvidenceReference,
    DateTimeOffset ObservedAt, DateTimeOffset AppliesFrom, DateTimeOffset AppliesUntil);
