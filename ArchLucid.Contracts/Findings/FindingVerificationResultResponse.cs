namespace ArchLucid.Contracts.Findings;

public sealed class FindingVerificationResultResponse
{
    public required string FindingId
    {
        get;
        init;
    }

    public required FindingVerificationStatus Status
    {
        get;
        init;
    }

    public required string TraceText
    {
        get;
        init;
    }
    /// <summary>Scope-checked evidence from the exact sealed source finding, when available.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FindingVerificationProvenance? VerificationProvenance { get; init; }

    /// <summary>Scope-checked provenance records from the sealed finding, using the same projection as public exports.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<FindingVerificationProvenance>? VerificationProvenanceRecords { get; init; }
}
