using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalPathEvidenceTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Id(1), Id(2), Id(3)), Id(4));
    private static readonly Requirement Left = new(Id(7), "left");
    private static readonly Requirement Right = new(Id(8), "right");
    private static readonly Requirement Inherited = new(Id(9), "inherited-control");

    [Fact]
    public void Separate_valid_hops_without_a_common_interval_cannot_support_a_conclusive_finding()
    {
        var assessment = Assess([Row(Left, 0, 6), Row(Right, 6, 12), Row(Inherited, 0, 12)]);
        Assert.Equal(Outcome.Incompatible, assessment.Status);
        Assert.Null(assessment.CommonFromUtc);

        var finding = new Finding { FindingId = "synthetic-temporal-path" };
        TemporalConclusionGate.MarkConclusiveFinding(finding, assessment);
        Assert.Contains("incompatible evidence times", Assert.Single(
            FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(new RunRecord(), [finding])));
    }

    [Fact]
    public void Verified_hops_and_inherited_control_support_only_their_common_effective_interval()
    {
        var assessment = Assess([Row(Right, 4, 9), Row(Inherited, 5, 7), Row(Left, 1, 10)]);
        Assert.Equal(Outcome.Coherent, assessment.Status);
        Assert.Equal(Start.AddMinutes(5), assessment.CommonFromUtc);
        Assert.Equal(Start.AddMinutes(7), assessment.CommonUntilUtc);
    }

    [Theory]
    [InlineData("missing-control")]
    [InlineData("foreign-snapshot")]
    [InlineData("substituted-receipt")]
    [InlineData("recreated-resource")]
    [InlineData("missing-hop")]
    [InlineData("incomplete-manifest")]
    public void Absent_or_wrong_bindings_never_produce_a_coherent_path(string variant)
    {
        Observation[] rows = [Row(Left, 0, 10), Row(Right, 0, 10), Row(Inherited, 0, 10)];
        var manifest = Bindings();
        string expectedReason;

        switch (variant)
        {
            case "missing-control":
                rows = rows[..2];
                expectedReason = "missing-ambiguous-or-unproven-validity";
                break;
            case "foreign-snapshot":
                rows[0] = rows[0] with { Scope = ProjectSnapshotScopeKey.Create(Scope.Project, Id(90)) };
                expectedReason = "path-evidence-identity-mismatch";
                break;
            case "substituted-receipt":
                rows[0] = rows[0] with { EvidenceId = "not-the-retained-reference" };
                expectedReason = "path-evidence-identity-mismatch";
                break;
            case "recreated-resource":
                rows[0] = rows[0] with { Subject = Left with { ResourceId = Id(100) } };
                expectedReason = "path-evidence-identity-mismatch";
                break;
            case "missing-hop":
                manifest = manifest with { Hops = [manifest.Hops[0]] };
                expectedReason = "path-evidence-incomplete";
                break;
            case "incomplete-manifest":
                manifest = manifest with { Complete = false };
                expectedReason = "path-evidence-incomplete";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(variant), variant, "Unexpected evidence test case.");
        }

        var assessment = TemporalPathEvidence.Assess(Scope, Candidate(), manifest, rows);
        Assert.Equal(Outcome.Unknown, assessment.Status);
        Assert.Equal(expectedReason, assessment.Reason);
        Assert.Null(assessment.CommonUntilUtc);
    }

    [Fact]
    public void Same_time_evidence_does_not_verify_an_unsupported_path_kind()
    {
        var assessment = TemporalPathEvidence.Assess(Scope, Candidate(PathKind.Privilege), Bindings(),
            [Row(Left, 0, 10), Row(Right, 0, 10), Row(Inherited, 0, 10)]);
        Assert.Equal(Outcome.Unknown, assessment.Status);
        Assert.Equal("unsupported-path-temporal-semantics", assessment.Reason);
    }

    private static Assessment Assess(Observation[] rows) =>
        TemporalPathEvidence.Assess(Scope, Candidate(), Bindings(), rows);

    private static TemporalPathEvidence.Manifest Bindings() => new(Scope, Id(5), true,
        [new(Id(11), Bind(Left)), new(Id(12), Bind(Right))], [Bind(Inherited)]);

    private static TemporalPathEvidence.Assertion Bind(Requirement subject) => new(subject, "receipt-" + subject.AssertionKey);

    private static SecurityEvidencePathWithHops Candidate(PathKind kind = PathKind.IntendedReachability) => new(new()
    {
        PathId = Id(5), SnapshotId = Scope.SnapshotId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
        ProjectId = Scope.ProjectId, PathKind = kind, PathConfidenceBand = PathConfidenceBand.HighlyLikely,
    }, [Hop(2, Right), Hop(1, Left)]);

    private static SecurityEvidencePathHopRecord Hop(int ordinal, Requirement subject) => new()
    {
        HopRowId = Id(10 + ordinal), PathId = Id(5), TenantId = Scope.TenantId, HopOrdinal = ordinal,
        CloudResourceId = subject.ResourceId, EvidenceReference = Bind(subject).EvidenceId,
        HopConfidenceBand = PathConfidenceBand.HighlyLikely,
    };

    private static Observation Row(Requirement subject, int from, int until) =>
        new(Scope, subject, Bind(subject).EvidenceId, Start, Start.AddMinutes(15), Start.AddMinutes(from + 1),
            Start.AddMinutes(16), Start.AddMinutes(from), Start.AddMinutes(until), TimeSpan.Zero, "pinned-version", true);

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}
