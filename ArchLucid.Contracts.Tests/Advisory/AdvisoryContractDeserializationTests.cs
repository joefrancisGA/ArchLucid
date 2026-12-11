using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Advisory.Learning;
using ArchLucid.Contracts.Advisory.Models;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Advisory;

[Trait("Category", "Unit")]
public sealed class AdvisoryContractDeserializationTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid ProfileId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid RunId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid RecommendationId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static readonly DateTime HistoryGeneratedUtc = DateTime.Parse(
        "2026-07-19T15:04:05Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedOpsJson = """
        {
          "status": {
            "environmentName": "pilot",
            "eligibleOutcomeCount": 4,
            "scopeLabel": "Northwind"
          },
          "latestProfile": {
            "tenantId": "11111111-1111-1111-1111-111111111111",
            "notes": ["kept"],
            "categoryWeights": { "Quality": 0.4 }
          },
          "history": [
            {
              "profileId": "22222222-2222-2222-2222-222222222222",
              "generatedUtc": "2026-07-19T15:04:05Z",
              "outcomeCount": 3,
              "algorithmVersion": "recommendation-ranking-v1",
              "isActive": true
            }
          ]
        }
        """;

    private const string PopulatedPlanJson = """
        {
          "runId": "33333333-3333-3333-3333-333333333333",
          "summaryNotes": ["Ship the gate"],
          "policyPackAdvisoryDefaults": { "severity": "high" },
          "recommendations": [{
            "recommendationId": "44444444-4444-4444-4444-444444444444",
            "title": "Tighten the gate",
            "category": "Quality",
            "rationale": "Rejects are low",
            "suggestedAction": "Raise the floor",
            "expectedImpact": "Fewer weak drafts",
            "urgency": "High",
            "priorityScore": 8
          }]
        }
        """;

    private const string PopulatedPreviewJson = """
        {
          "sourceRecordCount": 12,
          "eligibleRecordCount": 9,
          "correlationId": "corr-1",
          "weightDeltas": [{
            "featureGroup": "category",
            "feature": "Quality",
            "currentWeight": 0.2,
            "proposedWeight": 0.4
          }],
          "validationChecks": [{
            "name": "minimum-outcomes",
            "result": "Pass",
            "detail": "9 eligible"
          }]
        }
        """;

    [Fact]
    public void Deserialize_null_history_yields_empty_list_not_null()
    {
        const string json = """
            {
              "history": null
            }
            """;

        RecommendationLearningOpsPageResponse? result =
            JsonSerializer.Deserialize<RecommendationLearningOpsPageResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.History.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_status_yields_non_null_ops_status_not_null()
    {
        const string json = """
            {
              "status": null
            }
            """;

        RecommendationLearningOpsPageResponse? result =
            JsonSerializer.Deserialize<RecommendationLearningOpsPageResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Status.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_null_improvement_plan_collections_yield_empty_collections_not_null()
    {
        const string json = """
            {
              "recommendations": null,
              "summaryNotes": null,
              "policyPackAdvisoryDefaults": null
            }
            """;

        ImprovementPlan? result =
            JsonSerializer.Deserialize<ImprovementPlan>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Recommendations.Should().NotBeNull().And.BeEmpty();
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        result.PolicyPackAdvisoryDefaults.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_preview_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "weightDeltas": null,
              "validationChecks": null
            }
            """;

        RecommendationLearningPreviewResponse? result =
            JsonSerializer.Deserialize<RecommendationLearningPreviewResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.WeightDeltas.Should().NotBeNull().And.BeEmpty();
        result.ValidationChecks.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_learning_profile_collections_yield_empty_collections_not_null()
    {
        const string json = """
            {
              "categoryStats": null,
              "urgencyStats": null,
              "signalTypeStats": null,
              "categoryWeights": null,
              "urgencyWeights": null,
              "signalTypeWeights": null,
              "notes": null
            }
            """;

        RecommendationLearningProfile? result =
            JsonSerializer.Deserialize<RecommendationLearningProfile>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.CategoryStats.Should().NotBeNull().And.BeEmpty();
        result.UrgencyStats.Should().NotBeNull().And.BeEmpty();
        result.SignalTypeStats.Should().NotBeNull().And.BeEmpty();
        result.CategoryWeights.Should().NotBeNull().And.BeEmpty();
        result.UrgencyWeights.Should().NotBeNull().And.BeEmpty();
        result.SignalTypeWeights.Should().NotBeNull().And.BeEmpty();
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_proposed_profile_yields_empty_profile_not_null()
    {
        const string json = """
            {
              "proposedProfile": null
            }
            """;

        RecommendationLearningPreviewResponse? result =
            JsonSerializer.Deserialize<RecommendationLearningPreviewResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ProposedProfile.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_advisory_payloads_keep_empty_defaults()
    {
        const string json = "{}";
        DateTime beforeUtc = DateTime.UtcNow;

        RecommendationLearningOpsPageResponse? ops =
            JsonSerializer.Deserialize<RecommendationLearningOpsPageResponse>(json, ContractJson.Default);
        ImprovementPlan? plan = JsonSerializer.Deserialize<ImprovementPlan>(json, ContractJson.Default);
        RecommendationLearningPreviewResponse? preview =
            JsonSerializer.Deserialize<RecommendationLearningPreviewResponse>(json, ContractJson.Default);
        RecommendationLearningProfile? profile =
            JsonSerializer.Deserialize<RecommendationLearningProfile>(json, ContractJson.Default);

        DateTime afterUtc = DateTime.UtcNow;
        ops.Should().NotBeNull();
        plan.Should().NotBeNull();
        preview.Should().NotBeNull();
        profile.Should().NotBeNull();
        // Omitted properties never call setters, so the field initializers stay in place.
        AssertOmittedOps(ops!);
        AssertOmittedPlan(plan!, beforeUtc, afterUtc);
        AssertOmittedPreview(preview!);
        AssertOmittedProfile(profile!, beforeUtc, afterUtc);
    }

    [Fact]
    public void Deserialize_round_trips_populated_advisory_payloads()
    {
        RecommendationLearningOpsPageResponse? ops =
            JsonSerializer.Deserialize<RecommendationLearningOpsPageResponse>(PopulatedOpsJson, ContractJson.Default);
        ImprovementPlan? plan =
            JsonSerializer.Deserialize<ImprovementPlan>(PopulatedPlanJson, ContractJson.Default);
        RecommendationLearningPreviewResponse? preview =
            JsonSerializer.Deserialize<RecommendationLearningPreviewResponse>(PopulatedPreviewJson, ContractJson.Default);

        ops.Should().NotBeNull();
        plan.Should().NotBeNull();
        preview.Should().NotBeNull();

        RecommendationLearningOpsPageResponse? restoredOps =
            JsonSerializer.Deserialize<RecommendationLearningOpsPageResponse>(
                JsonSerializer.Serialize(ops, ContractJson.Default),
                ContractJson.Default);
        ImprovementPlan? restoredPlan = JsonSerializer.Deserialize<ImprovementPlan>(
            JsonSerializer.Serialize(plan, ContractJson.Default),
            ContractJson.Default);
        RecommendationLearningPreviewResponse? restoredPreview =
            JsonSerializer.Deserialize<RecommendationLearningPreviewResponse>(
                JsonSerializer.Serialize(preview, ContractJson.Default),
                ContractJson.Default);

        restoredOps.Should().NotBeNull();
        restoredPlan.Should().NotBeNull();
        restoredPreview.Should().NotBeNull();
        AssertPopulatedOps(restoredOps!, ops!.LatestProfile!.GeneratedUtc);
        AssertPopulatedPlan(restoredPlan!, plan!.GeneratedUtc);
        AssertPopulatedPreview(restoredPreview!);
    }

    private static void AssertOmittedOps(RecommendationLearningOpsPageResponse ops)
    {
        ops.Status.Should().NotBeNull();
        ops.Status.EnvironmentName.Should().BeEmpty();
        ops.Status.ScopeLabel.Should().Be("Tenant / Workspace / Project");
        ops.Status.ProfileState.Should().Be(RecommendationLearningProfileState.NotBuilt);
        ops.Status.MinimumRequiredOutcomes.Should().Be(RecommendationLearningAlgorithmVersions.MinimumEligibleOutcomes);
        ops.Status.RebuildBatchCap.Should().Be(RecommendationLearningAlgorithmVersions.RebuildBatchCap);
        ops.Status.Eligibility.Should().NotBeNull();
        ops.Status.ActiveProfile.Should().BeNull();
        ops.LatestProfile.Should().BeNull();
        ops.History.Should().NotBeNull().And.BeEmpty();
    }

    private static void AssertOmittedPlan(ImprovementPlan plan, DateTime beforeUtc, DateTime afterUtc)
    {
        plan.RunId.Should().Be(Guid.Empty);
        plan.ComparedToRunId.Should().BeNull();
        // GeneratedUtc is assigned when the object is constructed, not by JSON.
        plan.GeneratedUtc.Should().BeOnOrAfter(beforeUtc).And.BeOnOrBefore(afterUtc);
        plan.Recommendations.Should().NotBeNull().And.BeEmpty();
        plan.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        plan.PolicyPackAdvisoryDefaults.Should().NotBeNull().And.BeEmpty();
        plan.PolicyPackAdvisoryDefaults.Comparer.Should().Be(StringComparer.OrdinalIgnoreCase);
    }

    private static void AssertOmittedPreview(RecommendationLearningPreviewResponse preview)
    {
        preview.ProposedProfile.Should().NotBeNull();
        preview.WeightDeltas.Should().NotBeNull().And.BeEmpty();
        preview.ValidationChecks.Should().NotBeNull().And.BeEmpty();
        preview.SourceRecordCount.Should().Be(0);
        preview.EligibleRecordCount.Should().Be(0);
        preview.SourceDataStartUtc.Should().BeNull();
        preview.SourceDataEndUtc.Should().BeNull();
        preview.BuildDurationMs.Should().Be(0);
        preview.CorrelationId.Should().BeEmpty();
    }

    private static void AssertOmittedProfile(
        RecommendationLearningProfile profile,
        DateTime beforeUtc,
        DateTime afterUtc)
    {
        profile.TenantId.Should().Be(Guid.Empty);
        profile.GeneratedUtc.Should().BeOnOrAfter(beforeUtc).And.BeOnOrBefore(afterUtc);
        profile.CategoryStats.Should().BeEmpty();
        profile.UrgencyStats.Should().BeEmpty();
        profile.SignalTypeStats.Should().BeEmpty();
        profile.Notes.Should().BeEmpty();
        profile.CategoryWeights.Should().BeEmpty();
        profile.CategoryWeights.Comparer.Should().Be(StringComparer.OrdinalIgnoreCase);
        profile.UrgencyWeights.Comparer.Should().Be(StringComparer.OrdinalIgnoreCase);
        profile.SignalTypeWeights.Comparer.Should().Be(StringComparer.OrdinalIgnoreCase);
    }

    private static void AssertPopulatedOps(RecommendationLearningOpsPageResponse ops, DateTime latestGeneratedUtc)
    {
        ops.Status.EnvironmentName.Should().Be("pilot");
        ops.Status.EligibleOutcomeCount.Should().Be(4);
        ops.Status.ScopeLabel.Should().Be("Northwind");
        ops.LatestProfile.Should().NotBeNull();
        ops.LatestProfile!.TenantId.Should().Be(TenantId);
        ops.LatestProfile.Notes.Should().Equal("kept");
        ops.LatestProfile.CategoryWeights.Should().ContainKey("Quality").WhoseValue.Should().Be(0.4);
        ops.LatestProfile.GeneratedUtc.Should().Be(latestGeneratedUtc);
        RecommendationLearningProfileHistoryItem history = ops.History.Should().ContainSingle().Subject;
        history.ProfileId.Should().Be(ProfileId);
        history.GeneratedUtc.Should().Be(HistoryGeneratedUtc);
        history.OutcomeCount.Should().Be(3);
        history.AlgorithmVersion.Should().Be(RecommendationLearningAlgorithmVersions.V1);
        history.IsActive.Should().BeTrue();
    }

    private static void AssertPopulatedPlan(ImprovementPlan plan, DateTime generatedUtc)
    {
        plan.RunId.Should().Be(RunId);
        plan.GeneratedUtc.Should().Be(generatedUtc);
        plan.SummaryNotes.Should().Equal("Ship the gate");
        plan.PolicyPackAdvisoryDefaults.Should().ContainKey("severity").WhoseValue.Should().Be("high");
        ImprovementRecommendation recommendation = plan.Recommendations.Should().ContainSingle().Subject;
        recommendation.RecommendationId.Should().Be(RecommendationId);
        recommendation.Title.Should().Be("Tighten the gate");
        recommendation.Category.Should().Be("Quality");
        recommendation.Rationale.Should().Be("Rejects are low");
        recommendation.SuggestedAction.Should().Be("Raise the floor");
        recommendation.ExpectedImpact.Should().Be("Fewer weak drafts");
        recommendation.Urgency.Should().Be("High");
        recommendation.PriorityScore.Should().Be(8);
    }

    private static void AssertPopulatedPreview(RecommendationLearningPreviewResponse preview)
    {
        preview.SourceRecordCount.Should().Be(12);
        preview.EligibleRecordCount.Should().Be(9);
        preview.CorrelationId.Should().Be("corr-1");
        RecommendationLearningWeightDelta delta = preview.WeightDeltas.Should().ContainSingle().Subject;
        delta.FeatureGroup.Should().Be("category");
        delta.Feature.Should().Be("Quality");
        delta.CurrentWeight.Should().Be(0.2);
        delta.ProposedWeight.Should().Be(0.4);
        RecommendationLearningValidationCheck check = preview.ValidationChecks.Should().ContainSingle().Subject;
        check.Name.Should().Be("minimum-outcomes");
        check.Result.Should().Be("Pass");
        check.Detail.Should().Be("9 eligible");
    }
}
