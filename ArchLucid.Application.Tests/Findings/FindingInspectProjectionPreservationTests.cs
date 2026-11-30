using System.Reflection;
using System.Text.Json;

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

    [Fact]
    public void TrustEnrichment_changes_only_trust_and_display_fields()
    {
        (FindingInspectResponse source, Dictionary<PropertyInfo, object?> originalValues) = PopulatedFinding();

        FindingInspectResponse result = FindingInspectTrustLabelEnricher.Enrich(source, new FindingTrustLabelMapper());

        Assert.NotSame(source, result);
        Assert.Equal(nameof(FindingTrustLabel.SimulatorDerived), result.TrustLabel);
        Assert.False(string.IsNullOrWhiteSpace(result.TrustLabelReason));
        Assert.Equal("Mixed", result.RunExecutionModeDisplayLabel);
        Assert.Contains("per-agent traces", result.RunExecutionModeDetail);
        AssertOnlyOverlayFieldsChanged(source, result, originalValues,
            nameof(FindingInspectResponse.TrustLabel),
            nameof(FindingInspectResponse.TrustLabelReason),
            nameof(FindingInspectResponse.RunExecutionModeDisplayLabel),
            nameof(FindingInspectResponse.RunExecutionModeDetail));
    }

    [Fact]
    public void ExternalTracking_without_linked_revisit_preserves_persisted_date_and_clears_ticket_fields()
    {
        FindingInspectResponse source = new()
        {
            RevisitDueUtc = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero),
            Provider = "Jira",
            ExternalKey = "AL-42",
            TrackedExternally = true,
        };

        FindingInspectResponse result = source.WithExternalTracking(new RunFindingExternalTrackingProjection());

        Assert.Equal(source.RevisitDueUtc, result.RevisitDueUtc);
        Assert.Null(result.Provider);
        Assert.Null(result.ExternalKey);
        Assert.False(result.TrackedExternally);
        Assert.Equal("AL-42", source.ExternalKey);
    }

    [Fact]
    public void TrustEnrichment_preserves_json_shape_and_keeps_run_inputs_private()
    {
        FindingInspectResponse source = PersistedFinding();
        FindingInspectResponse result = FindingInspectTrustLabelEnricher.Enrich(source, new FindingTrustLabelMapper());
        string json = JsonSerializer.Serialize(result);
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.False(document.RootElement.TryGetProperty(nameof(FindingInspectResponse.RunStructuralExecutionMode), out _));
        Assert.False(document.RootElement.TryGetProperty(nameof(FindingInspectResponse.RunRealModeFellBackToSimulator), out _));
        FindingInspectResponse restored = Assert.IsType<FindingInspectResponse>(JsonSerializer.Deserialize<FindingInspectResponse>(json));
        Assert.Equal(source.LatestDispositionEventId, restored.LatestDispositionEventId);
        Assert.Equal(result.TrustLabel, restored.TrustLabel);
        Assert.Equal(result.RunExecutionModeDisplayLabel, restored.RunExecutionModeDisplayLabel);
        Assert.Equal(result.RevisitDueUtc, restored.RevisitDueUtc);
    }

    [Fact]
    public void Reasoning_and_tracking_change_only_their_own_fields()
    {
        (FindingInspectResponse source, Dictionary<PropertyInfo, object?> originalValues) = PopulatedFinding();
        FindingInspectResponse withReasoning = source.WithReasoningSummaryFromBuilder(new StubBuilder());
        Assert.Equal("Computed explanation", withReasoning.ReasoningSummary);
        AssertOnlyOverlayFieldsChanged(source, withReasoning, originalValues,
            nameof(FindingInspectResponse.ReasoningSummary));

        FindingInspectResponse withTracking = source.WithExternalTracking(new RunFindingExternalTrackingProjection
        {
            Provider = "Jira",
            ExternalKey = "AL-42",
        });

        Assert.Equal("AL-42", withTracking.ExternalKey);
        AssertOnlyOverlayFieldsChanged(source, withTracking, originalValues,
            nameof(FindingInspectResponse.Provider),
            nameof(FindingInspectResponse.ExternalKey),
            nameof(FindingInspectResponse.ExternalUrl),
            nameof(FindingInspectResponse.ItsmLinkedTicketsSummary),
            nameof(FindingInspectResponse.TrackedExternally),
            nameof(FindingInspectResponse.ExternalTrackingSummary));
    }

    private static (FindingInspectResponse Source, Dictionary<PropertyInfo, object?> Values) PopulatedFinding()
    {
        FindingInspectResponse source = new();
        Dictionary<PropertyInfo, object?> originalValues = new();
        foreach (PropertyInfo property in typeof(FindingInspectResponse).GetProperties())
        {
            property.SetValue(source, SampleValue(property));
            originalValues.Add(property, property.GetValue(source));
        }
        return (source, originalValues);
    }

    private static void AssertOnlyOverlayFieldsChanged(
        FindingInspectResponse source,
        FindingInspectResponse result,
        Dictionary<PropertyInfo, object?> originalValues,
        params string[] ownedFields)
    {
        foreach ((PropertyInfo property, object? value) in originalValues)
        {
            Assert.Equal(value, property.GetValue(source));
            if (!ownedFields.Contains(property.Name))
            {
                Assert.True(Equals(value, property.GetValue(result)), $"Overlay changed {property.Name}.");
            }
        }
    }

    private static object SampleValue(PropertyInfo property)
    {
        Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (type == typeof(StructuralExecutionMode))
            return StructuralExecutionMode.Mixed;

        if (type.IsEnum)
            return Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!;

        if (type == typeof(string))
            return property.Name + " fixture";

        if (type == typeof(bool))
            return true;

        if (type == typeof(Guid))
            return Guid.Parse("7cbfe58f-f2cc-4a3e-b4dd-ed9e2f315915");

        if (type == typeof(DateTimeOffset))
            return new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

        if (type == typeof(int))
            return 87;

        if (type == typeof(double))
            return 0.87;

        if (type == typeof(JsonElement))
            return JsonSerializer.SerializeToElement(new { ready = true });

        if (type == typeof(IReadOnlyList<string>))
            return new[] { "Review resource" };

        if (type == typeof(IReadOnlyList<FindingInspectEvidenceItem>))
            return new[] { new FindingInspectEvidenceItem { Excerpt = "node-1" } };

        throw new InvalidOperationException($"Add an inspect fixture value for {property.Name} ({type}).");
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
