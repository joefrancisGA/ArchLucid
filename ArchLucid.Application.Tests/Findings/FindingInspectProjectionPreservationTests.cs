using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class FindingInspectProjectionPreservationTests
{
    [Fact]
    public void WithReasoningSummary_preservesStoredFindingMetadata()
    {
        FindingInspectResponse source = PersistedFinding();
        FindingInspectResponse result = source.WithReasoningSummaryFromBuilder(new StubBuilder());

        Assert.NotSame(source, result);
        Assert.Equal("Computed explanation", result.ReasoningSummary);
        Assert.Null(source.ReasoningSummary);
        AssertMetadataPreserved(source, result);
    }

    [Fact]
    public void WithExternalTracking_andReasoningSummary_preserveStoredFindingMetadata()
    {
        FindingInspectResponse source = PersistedFinding();
        DateTimeOffset linkedRevisit = source.RevisitDueUtc!.Value.AddDays(7);
        RunFindingExternalTrackingProjection tracking = new()
        {
            Provider = "Jira",
            ExternalKey = "AL-42",
            RevisitDueUtc = linkedRevisit,
            TrackedExternally = true,
        };

        FindingInspectResponse direct = source.WithExternalTracking(tracking);
        FindingInspectResponse chained = source.WithReasoningSummaryFromBuilder(new StubBuilder()).WithExternalTracking(tracking);

        AssertMetadataPreserved(source, direct);
        AssertMetadataPreserved(source, chained);
        Assert.Equal("AL-42", chained.ExternalKey);
        Assert.True(chained.TrackedExternally);
        Assert.Equal(linkedRevisit, chained.RevisitDueUtc);
        Assert.Equal("Computed explanation", chained.ReasoningSummary);
        Assert.Null(source.ExternalKey);
        Assert.Same(source, source.WithExternalTracking(null));
    }

    private static FindingInspectResponse PersistedFinding() => new()
    {
        FindingId = "finding-1",
        RunId = Guid.Parse("de4eeadb-d23e-4c6f-a417-a01dcf039798"),
        Classification = FindingClassification.ChecklistCoverage,
        Treatment = FindingTreatment.DemoteToChecklist,
        SemanticSupportBand = FindingSemanticSupportBand.Unchecked,
        Severity = FindingSeverity.Warning,
        SeverityStored = true,
        HumanReviewStatusStored = true,
        LatestDispositionEventId = Guid.Parse("7cbfe58f-f2cc-4a3e-b4dd-ed9e2f315915"),
        LatestDispositionRowVersionBase64 = "AQIDBA==",
        LatestDispositionReviewerUserId = "reviewer",
        AssignedToUserId = "owner",
        RemediationDueUtc = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero),
        RevisitDueUtc = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero),
        RunStructuralExecutionMode = StructuralExecutionMode.Mixed,
        RunRealModeFellBackToSimulator = true,
        RunExecutionModeDisplayLabel = "Mixed execution",
        RunExecutionModeDetail = "One agent fell back to simulator.",
    };

    private static void AssertMetadataPreserved(FindingInspectResponse source, FindingInspectResponse enriched)
    {
        Assert.Equal(source.FindingId, enriched.FindingId);
        Assert.Equal(source.RunId, enriched.RunId);
        Assert.Equal(source.Classification, enriched.Classification);
        Assert.Equal(source.Treatment, enriched.Treatment);
        Assert.Equal(source.SemanticSupportBand, enriched.SemanticSupportBand);
        Assert.Equal(source.Severity, enriched.Severity);
        Assert.Equal(source.SeverityStored, enriched.SeverityStored);
        Assert.Equal(source.HumanReviewStatusStored, enriched.HumanReviewStatusStored);
        Assert.Equal(source.LatestDispositionEventId, enriched.LatestDispositionEventId);
        Assert.Equal(source.LatestDispositionRowVersionBase64, enriched.LatestDispositionRowVersionBase64);
        Assert.Equal(source.LatestDispositionReviewerUserId, enriched.LatestDispositionReviewerUserId);
        Assert.Equal(source.AssignedToUserId, enriched.AssignedToUserId);
        Assert.Equal(source.RemediationDueUtc, enriched.RemediationDueUtc);
        Assert.Equal(source.RunStructuralExecutionMode, enriched.RunStructuralExecutionMode);
        Assert.Equal(source.RunRealModeFellBackToSimulator, enriched.RunRealModeFellBackToSimulator);
        Assert.Equal(source.RunExecutionModeDisplayLabel, enriched.RunExecutionModeDisplayLabel);
        Assert.Equal(source.RunExecutionModeDetail, enriched.RunExecutionModeDetail);
    }

    private sealed class StubBuilder : IReasoningSummaryBuilder
    {
        public string TryBuild(FindingInspectResponse inspect) => "Computed explanation";
    }
}
