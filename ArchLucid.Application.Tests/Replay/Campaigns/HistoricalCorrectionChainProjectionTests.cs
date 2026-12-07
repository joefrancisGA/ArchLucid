using System.Security.Cryptography;
using System.Text;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Core.Scoping;
using static ArchLucid.Application.Replay.Historical.Campaigns.HistoricalCorrectionChainProjection;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HistoricalCorrectionChainProjectionTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    [Fact]
    public void Two_approved_links_keep_original_and_intermediate_proof_and_ignore_a_foreign_branch()
    {
        var originalBytes = Encoding.UTF8.GetBytes("original sealed assessment");
        var original = Guid.NewGuid();
        string digest = Hash(originalBytes);
        var first = Create(original, digest);
        var second = Create(first.Comparison.VerifiedCorrectionReference, first.Comparison.CorrectedOutputSha256);
        var foreign = Create(original, digest) with { Scope = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid()) };
        var view = Project(Scope, original, digest, [second, foreign, first], coverageComplete: true);

        Assert.Equal(State.Resolved, view.Status);
        Assert.Equal(original, view.Original);
        Assert.Equal(second.Comparison.VerifiedCorrectionReference, view.Latest);
        Assert.Equal(new[] { first, second }, view.History);
        Assert.Equal(digest, Hash(originalBytes));
        Assert.NotEqual(second.Comparison.OriginalDescriptorSha256, second.PredecessorContentSha256);
        var incomplete = Project(Scope, original, digest, [first], coverageComplete: false);
        Assert.Equal(State.Unverified, incomplete.Status);
        Assert.Null(incomplete.Latest);
    }

    [Fact]
    public void Branches_stale_predecessor_and_cycles_cannot_select_a_latest_assessment()
    {
        var original = Guid.NewGuid();
        string digest = Hash([1, 2, 3]);
        var first = Create(original, digest);
        var possible = Create(first.Comparison.VerifiedCorrectionReference, first.Comparison.CorrectedOutputSha256);
        var branch = Create(possible.Comparison.OriginalAssessmentId, possible.PredecessorContentSha256);
        var ambiguous = Project(Scope, original, digest, [possible, branch, first], coverageComplete: true);
        Assert.Equal(State.Ambiguous, ambiguous.Status);
        Assert.Null(ambiguous.Latest);
        Assert.Equal(first, Assert.Single(ambiguous.History));

        var dismissed = possible with { Comparison = possible.Comparison with { SupersessionApprovalId = null } };
        Assert.Equal(first.Comparison.VerifiedCorrectionReference, Project(Scope, original, digest, [first, dismissed], coverageComplete: true).Latest);
        var stale = Project(Scope, original, digest, [first, possible with { PredecessorContentSha256 = digest }], coverageComplete: true);
        Assert.Equal(State.Unverified, stale.Status);
        Assert.Null(stale.Latest);

        var cycle = possible with { Comparison = possible.Comparison with { VerifiedCorrectionReference = original } };
        Assert.Equal(State.Unverified, Project(Scope, original, digest, [first, cycle], coverageComplete: true).Status);
    }

    [Fact]
    public void Conflicting_stale_binding_cannot_reuse_an_approval_for_a_sealed_successor()
    {
        var originalBytes = Encoding.UTF8.GetBytes("sealed original with held evidence");
        var correctedBytes = Encoding.UTF8.GetBytes("separately sealed correction");
        var original = Guid.NewGuid();
        string originalDigest = Hash(originalBytes);
        var approved = Create(original, originalDigest);
        approved = approved with
        {
            Comparison = approved.Comparison with { CorrectedOutputSha256 = Hash(correctedBytes) },
        };
        var stale = approved with { PredecessorContentSha256 = Hash([1, 2, 3]) };
        var foreign = stale with { Scope = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid()) };

        foreach (var receipts in new[] { new[] { approved, stale }, new[] { stale, approved } })
        {
            var ambiguous = Project(Scope, original, originalDigest, receipts, coverageComplete: true);
            Assert.Equal(State.Ambiguous, ambiguous.Status);
            Assert.Null(ambiguous.Latest);
            Assert.Empty(ambiguous.History);
        }

        var valid = Project(Scope, original, originalDigest, [approved, approved, foreign], coverageComplete: true);
        Assert.Equal(State.Resolved, valid.Status);
        Assert.Equal(approved.Comparison.VerifiedCorrectionReference, valid.Latest);
        Assert.Equal(Hash(correctedBytes), Assert.Single(valid.History).Comparison.CorrectedOutputSha256);
        Assert.Equal(original, valid.Original);
        Assert.Equal(originalDigest, Hash(originalBytes));
    }

    private static Link Create(Guid original, string digest) => new(Scope, digest,
        new(original, new string('d', 64), Guid.NewGuid(), Hash(Guid.NewGuid().ToByteArray()),
            "sha256:" + new string('c', 64), [], ["authority"], At, Guid.NewGuid()));
}
