using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class CoverageEngineeringPolicyTests
{
    private static readonly Guid Assessment = new("11111111-1111-4111-8111-111111111111");
    private static readonly Guid Evidence = new("22222222-2222-4222-8222-222222222222");
    private static readonly DateTime ObservedUtc = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Repeated_scoped_inventory_rows_make_one_sanitized_unsupported_subject()
    {
        var row = new ResourceAnalysisCoverageRow("/private/subscription/alpha", "sensitive-asset", "Microsoft.New/preview",
            null, "unsupported", "capability_unsupported", null, null, null);
        var signal = Assert.Single(Signals(row, row with { ResourceId = "/private/other", ResourceType = "microsoft.new/preview" }));
        Assert.Equal("microsoft.new/preview", signal.ResourceType);
        Assert.Equal("unmapped-resource", signal.Dimension);
        Assert.DoesNotContain("sensitive-asset", signal.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("/private/", signal.ToString(), StringComparison.Ordinal);
        Assert.True(CoverageEngineeringSignalPolicy.ShouldEscalate(signal.Observation, null));
    }

    [Fact]
    public void Missing_permissions_and_exclusions_are_not_engineering_regressions()
    {
        var row = new ResourceAnalysisCoverageRow("resource", "resource", "Microsoft.Storage/storageAccounts",
            "data-protection", "partial", "permission_denied", null, "baseline", 3);
        Assert.Empty(Signals(row, row with { State = "not_applicable", Reason = "explicit_exclusion" },
            row with { State = "failed", Reason = "timed_out" }));
        var degraded = Assert.Single(Signals(row with { State = "failed", Reason = "execution_failed" }));
        Assert.False(CoverageEngineeringSignalPolicy.ShouldEscalate(degraded.Observation, null));
        Assert.True(CoverageEngineeringSignalPolicy.ShouldEscalate(degraded.Observation, 2));
        Assert.Equal(3, CoverageEngineeringSignalPolicy.Severity(degraded.Dimension, degraded.Observation));
    }

    [Fact]
    public void Verified_new_dimension_does_not_claim_the_entire_unmapped_type()
    {
        var row = new ResourceAnalysisCoverageRow("resource", "resource", "Microsoft.Storage/storageAccounts",
            "data-protection", "evaluated_without_findings", "verified_evaluation", 0, "baseline", 4);
        var signals = Signals(row);
        Assert.Equal(2, signals.Count);
        Assert.All(signals, signal => Assert.Equal("data-protection", signal.EvaluatedDimension));
        Assert.All(signals, signal => Assert.Equal(Evidence, signal.EvidenceArtifactId));
        Assert.Empty(Signals(row with { FindingCount = null }));
    }

    [Fact]
    public void Human_review_plus_current_verified_execution_is_required_to_count_a_gain()
    {
        var docket = new CoverageEngineeringCase
        {
            Status = "triaged", OwnerId = "jwt:owner", VerifiedRevision = 4, GapRevision = 3,
            VerifiedDimension = "data-protection", VerifiedAssessmentId = Assessment,
        };
        var proof = new CoverageEngineeringReview(null, "support_verified", new string('a', 64), Assessment,
            "Independent review of the approved non-tenant test fixture.");
        Assert.True(CoverageEngineeringReviewPolicy.CanRecord(docket, "jwt:reader", proof));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(docket, "jwt:OWNER", proof));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(docket, "jwt:reader", proof with { FixtureDigest = null }));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(docket, "jwt:reader", proof with { ProofAssessmentId = Evidence }));
        docket.GapRevision = 4;
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(docket, "jwt:reader", proof));
    }

    private static IReadOnlyList<CoverageEngineeringSignal> Signals(params ResourceAnalysisCoverageRow[] rows) =>
        CoverageEngineeringSignalPolicy.Create("authority", Assessment, ObservedUtc,
            new ResourceAnalysisCoverageDetail(1, "incomplete", Evidence, new Dictionary<string, int>(), 0, rows));
}
