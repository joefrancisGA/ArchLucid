using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>A historical, property-scoped verification observation. It is not a path verdict.</summary>
public sealed record SecurityEvidencePathReportVerificationResponse(
    Guid PathId, Guid ExplanationId, DateTime RecordedUtc, InventoryFalsificationProbe Verification)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FindingVerificationProvenance? VerificationProvenance { get; init; }
}
