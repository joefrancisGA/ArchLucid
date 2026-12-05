using ArchLucid.Application.InfraEvidence.AuditEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Unit")]
public sealed class AuditEvidenceFreshnessBoundaryTests
{
    [Theory]
    [InlineData("30")]
    [InlineData("30d")]
    [InlineData("30 days")]
    [InlineData("P30D")]
    public void Parse_recognizes_unambiguous_day_durations(string input)
    {
        AuditEvidenceFreshnessPolicy policy = AuditEvidenceFreshnessParser.Parse(input);

        Assert.True(policy.IsParseable);
        Assert.Equal(30, policy.FreshDays);
        Assert.Equal(30, policy.StaleDays);
        Assert.Equal(60, policy.ExpireDays);
    }

    [Theory]
    [InlineData("24 hours")]
    [InlineData("P1M")]
    [InlineData("-30d")]
    [InlineData("1073741824d")]
    public void Invalid_duration_cannot_mark_recent_evidence_current(string input)
    {
        AuditEvidenceFreshnessPolicy policy = AuditEvidenceFreshnessParser.Parse(input);
        DateTime referenceUtc = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);

        Assert.False(policy.IsParseable);
        AuditEvidenceFreshnessStatus status =
            AuditEvidenceFreshnessClassifier.Classify(referenceUtc.AddHours(-6), referenceUtc, policy);
        Assert.Equal(AuditEvidenceFreshnessStatus.Unknown, status);
        Assert.True(AuditEvidenceFreshnessGate.BlocksCurrentAssessment(status));
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Future_collection_cannot_count_as_current_evidence(DateTimeKind kind)
    {
        DateTime referenceUtc = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        DateTime collected = DateTime.SpecifyKind(referenceUtc.AddTicks(1), kind);

        AuditEvidenceFreshnessStatus status = AuditEvidenceFreshnessClassifier.Classify(
            collected, referenceUtc, AuditEvidenceFreshnessParser.Parse("30d"));

        Assert.Equal(AuditEvidenceFreshnessStatus.Unknown, status);
        Assert.True(AuditEvidenceFreshnessGate.BlocksCurrentAssessment(status));
        Assert.Equal(AuditEvidenceFreshnessStatus.Current, AuditEvidenceFreshnessClassifier.Classify(
            referenceUtc, referenceUtc, AuditEvidenceFreshnessParser.Parse("30d")));
    }

    [Theory]
    [InlineData(0, AuditEvidenceFreshnessStatus.Aging)]
    [InlineData(1, AuditEvidenceFreshnessStatus.Stale)]
    public void Collected_sql_utc_ticks_use_the_same_threshold_as_explicit_utc(
        int minutesPastThirtyDays, AuditEvidenceFreshnessStatus expected)
    {
        DateTime referenceUtc = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        DateTime collected = DateTime.SpecifyKind(
            referenceUtc.AddDays(-30).AddMinutes(-minutesPastThirtyDays), DateTimeKind.Unspecified);

        Assert.Equal(expected, AuditEvidenceFreshnessClassifier.Classify(
            collected, referenceUtc, AuditEvidenceFreshnessParser.Parse("30d")));
    }

    [Theory]
    [InlineData(0, AuditEvidenceFreshnessStatus.Expired)]
    [InlineData(1, AuditEvidenceFreshnessStatus.Current)]
    public void Manual_expiration_uses_utc_even_when_sql_omits_the_kind(
        int remainingMinutes, AuditEvidenceFreshnessStatus expected)
    {
        DateTime referenceUtc = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        DateTime expiration = DateTime.SpecifyKind(referenceUtc.AddMinutes(remainingMinutes), DateTimeKind.Unspecified);

        Assert.Equal(expected, AuditManualEvidenceFreshnessClassifier.Classify(expiration, referenceUtc));
    }

    [Theory]
    [InlineData(0, AuditEvidenceFreshnessStatus.Stale)]
    [InlineData(1, AuditEvidenceFreshnessStatus.Expired)]
    public void Classify_stays_stale_at_the_expiry_boundary_and_expires_beyond_it(
        int minutesOlderThanSixtyDays, AuditEvidenceFreshnessStatus expected)
    {
        DateTime referenceUtc = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        DateTime collectedUtc = referenceUtc.AddDays(-60).AddMinutes(-minutesOlderThanSixtyDays);

        Assert.Equal(expected, AuditEvidenceFreshnessClassifier.Classify(
            collectedUtc, referenceUtc, AuditEvidenceFreshnessParser.Parse("30d")));
    }
}
