using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class IndependentFindingVerificationReceiptTests
{
    private const string ClaimValue = "public-access-disabled";
    private const string ContraryObservation = "public-access-enabled";
    private static readonly DateTime Captured = new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ClaimVerifierExecution Generator = new(
        Guid.Parse("00000000-0000-0000-0000-000000000001"), "fixture-generator", "model-family-a", "2", UsedFallback: false);

    [Fact]
    public void Separate_executed_model_receipt_binds_one_claim_scope_evidence_and_actual_verdict()
    {
        PinnedFindingClaim claim = Claim();
        var verifier = new SyntheticVerifier();
        IndependentFindingVerificationAttempt attempt = verifier.Check(claim, ClaimValue, ContraryObservation);

        var receipt = Assert.IsType<IndependentFindingVerificationReceipt>(
            IndependentFindingVerificationReceipt.TryCreate(claim, Generator, attempt));

        Assert.Equal(1, verifier.Calls);
        Assert.Equal(attempt.Verifier, receipt.Verifier);
        Assert.NotEqual(receipt.Generator.InvocationId, receipt.Verifier.InvocationId);
        Assert.Equal(attempt.VerifiedUtc, receipt.VerifiedUtc);
        Assert.Equal("3", receipt.Provenance.VerifierVersion);
        Assert.Equal(VerificationMethodKind.IndependentModel, receipt.Provenance.Method);
        Assert.Equal(VerificationIndependenceKind.Independent, receipt.Provenance.Independence);
        Assert.Equal(VerificationEvidenceOutcome.Contradicted, receipt.Provenance.Outcome);
        Assert.Equal(claim.FindingId, receipt.Provenance.SubjectId);
        Assert.Equal(claim.TenantId, receipt.Provenance.TenantId);
        Assert.Equal(claim.WorkspaceId, receipt.Provenance.WorkspaceId);
        Assert.Equal(claim.ProjectId, receipt.Provenance.ProjectId);
        Assert.Equal(claim.FindingsSnapshotId, receipt.Provenance.SourceSnapshotId);
        Assert.Equal(claim.EvidenceSnapshotId, receipt.Provenance.EvidenceSnapshotId);
        Assert.Equal(claim.EvidenceRowId, receipt.Provenance.EvidenceRowId);
        Assert.Equal(claim.ClaimSha256, receipt.ClaimSha256);
        Assert.Equal(claim.EvidenceSha256, receipt.EvidenceSha256);
    }

    [Theory]
    [InlineData("same-canonical-model")]
    [InlineData("same-invocation")]
    [InlineData("fallback")]
    [InlineData("missing-version")]
    [InlineData("unknown-model")]
    [InlineData("other-project")]
    [InlineData("other-claim")]
    [InlineData("other-evidence")]
    [InlineData("earlier-than-capture")]
    public void Agreement_without_independent_bound_execution_does_not_create_a_receipt(string variant)
    {
        PinnedFindingClaim claim = Claim(ClaimValue);
        IndependentFindingVerificationAttempt attempt = new SyntheticVerifier().Check(claim, ClaimValue, ClaimValue);
        Assert.Equal(VerificationEvidenceOutcome.Supported, attempt.Verdict);
        attempt = variant switch
        {
            "same-canonical-model" => attempt with
                { Verifier = attempt.Verifier with { CanonicalModelId = Generator.CanonicalModelId.ToUpperInvariant() } },
            "same-invocation" => attempt with { Verifier = attempt.Verifier with { InvocationId = Generator.InvocationId } },
            "fallback" => attempt with { Verifier = attempt.Verifier with { UsedFallback = true } },
            "missing-version" => attempt with { Verifier = attempt.Verifier with { ModelVersion = "" } },
            "unknown-model" => attempt with { Verifier = attempt.Verifier with { CanonicalModelId = "unknown" } },
            "other-project" => attempt with { CheckedClaim = claim with { ProjectId = Guid.NewGuid() } },
            "other-claim" => attempt with { CheckedClaim = claim with { ClaimSha256 = Digest("different claim") } },
            "other-evidence" => attempt with { CheckedClaim = claim with { EvidenceSha256 = Digest("different evidence") } },
            "earlier-than-capture" => attempt with { VerifiedUtc = Captured.AddMinutes(-1) },
            _ => throw new ArgumentException("Unknown fixture variant.", nameof(variant)),
        };

        Assert.Null(IndependentFindingVerificationReceipt.TryCreate(claim, Generator, attempt));
    }

    private static PinnedFindingClaim Claim(string observedValue = ContraryObservation) => new("synthetic-finding", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Digest(ClaimValue), Digest(observedValue), Captured);

    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed class SyntheticVerifier
    {
        internal int Calls { get; private set; }

        internal IndependentFindingVerificationAttempt Check(PinnedFindingClaim claim, string claimValue, string observedValue)
        {
            Calls++;
            Assert.Equal(claim.ClaimSha256, Digest(claimValue));
            Assert.Equal(claim.EvidenceSha256, Digest(observedValue));
            var verdict = claimValue == observedValue ? VerificationEvidenceOutcome.Supported : VerificationEvidenceOutcome.Contradicted;
            var executed = new ClaimVerifierExecution(Guid.NewGuid(), "fixture-verifier", "model-family-b", "3",
                UsedFallback: false);
            return new IndependentFindingVerificationAttempt(claim, executed, verdict, Captured.AddMinutes(1));
        }
    }
}
