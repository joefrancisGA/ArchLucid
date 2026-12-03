using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Findings;

/// <summary>Identity from a retained execution record, never a requested tier or deployment alias.</summary>
internal sealed record ClaimVerifierExecution(
    Guid InvocationId, string ProviderId, string CanonicalModelId, string ModelVersion, bool UsedFallback);

internal sealed record PinnedFindingClaim(
    string FindingId, Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid FindingsSnapshotId,
    Guid EvidenceSnapshotId, Guid EvidenceRowId, string ClaimSha256, string EvidenceSha256, DateTime CapturedUtc);

internal sealed record IndependentFindingVerificationAttempt(
    PinnedFindingClaim CheckedClaim, ClaimVerifierExecution Verifier, VerificationEvidenceOutcome Verdict, DateTime VerifiedUtc);

/// <summary>Non-authoritative receipt for one independently verified finding and immutable evidence row.</summary>
internal sealed record IndependentFindingVerificationReceipt(
    FindingVerificationProvenance Provenance, string ClaimSha256, string EvidenceSha256,
    ClaimVerifierExecution Generator, ClaimVerifierExecution Verifier, DateTime VerifiedUtc)
{
    // The caller must have resolved both executions and the pinned claim from trusted scoped records.
    // A requested deployment, a model tier or an agreement score alone is not an execution record.
    internal static IndependentFindingVerificationReceipt? TryCreate(
        PinnedFindingClaim claim, ClaimVerifierExecution generator, IndependentFindingVerificationAttempt attempt)
    {
        var verifier = attempt.Verifier;

        if (!ValidExecution(generator))
            return null;

        if (!ValidExecution(verifier))
            return null;

        if (generator.InvocationId == verifier.InvocationId)
            return null;

        if (string.Equals(generator.CanonicalModelId, verifier.CanonicalModelId, StringComparison.OrdinalIgnoreCase))
            return null;

        // Ensure the attempt was checked against exactly this pinned claim (record equality compares all fields).
        if (claim != attempt.CheckedClaim)
            return null;

        if (!ValidIdentity(claim.FindingId))
            return null;

        if (claim.TenantId == Guid.Empty || claim.WorkspaceId == Guid.Empty || claim.ProjectId == Guid.Empty ||
            claim.FindingsSnapshotId == Guid.Empty || claim.EvidenceSnapshotId == Guid.Empty || claim.EvidenceRowId == Guid.Empty)
            return null;

        if (!ValidHash(claim.ClaimSha256) || !ValidHash(claim.EvidenceSha256))
            return null;

        if (claim.CapturedUtc == default || claim.CapturedUtc.Kind != DateTimeKind.Utc)
            return null;

        if (attempt.VerifiedUtc.Kind != DateTimeKind.Utc || attempt.VerifiedUtc < claim.CapturedUtc)
            return null;

        if (attempt.Verdict is not (VerificationEvidenceOutcome.Supported or VerificationEvidenceOutcome.Contradicted))
            return null;

        var provenance = new FindingVerificationProvenance(
            SubjectKind: VerificationSubjectKind.Finding,
            SubjectId: claim.FindingId,
            MethodKind: VerificationMethodKind.IndependentModel,
            IndependenceKind: VerificationIndependenceKind.Independent,
            Outcome: attempt.Verdict,
            ModelVersion: verifier.ModelVersion,
            TenantId: claim.TenantId,
            WorkspaceId: claim.WorkspaceId,
            ProjectId: claim.ProjectId,
            FindingsSnapshotId: claim.FindingsSnapshotId,
            EvidenceSnapshotId: claim.EvidenceSnapshotId,
            CloudResourceId: null,
            EvidenceRowId: claim.EvidenceRowId,
            CapturedUtc: claim.CapturedUtc,
            MaximumCaptureAgeHours: null,
            PropertyKey: null,
            ObservedValue: null,
            Limitations: "Model assessment of one pinned claim and evidence row. No deterministic proof or authority promotion.");
        return new IndependentFindingVerificationReceipt(
            provenance, claim.ClaimSha256, claim.EvidenceSha256, generator, verifier, attempt.VerifiedUtc);
    }

    private static bool ValidExecution(ClaimVerifierExecution execution) =>
        execution.InvocationId != Guid.Empty && !execution.UsedFallback && ValidIdentity(execution.ProviderId) &&
        ValidIdentity(execution.CanonicalModelId) && ValidIdentity(execution.ModelVersion);

    private static bool ValidIdentity(string value) => value is { Length: > 0 and <= 256 } &&
        value == value.Trim() && !value.Any(char.IsControl) &&
        !string.Equals(value, "unknown", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(value, "unspecified", StringComparison.OrdinalIgnoreCase);

    private static bool ValidHash(string value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}
