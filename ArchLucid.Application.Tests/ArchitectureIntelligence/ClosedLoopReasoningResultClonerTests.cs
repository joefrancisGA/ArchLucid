using System.Text.Json;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using FluentAssertions;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ClosedLoopReasoningResultClonerTests
{
    [Fact]
    public void Clone_preserves_dictionary_product_finding_payload_runtime_type()
    {
        Dictionary<string, string> payload = new(StringComparer.Ordinal) { ["key"] = "value" };
        ClosedLoopReasoningResult source = new()
        {
            ProductFindings =
            [
                new Finding
                {
                    FindingId = "finding-payload",
                    FindingType = "gap",
                    Category = "security",
                    EngineType = "specialist",
                    Severity = FindingSeverity.Error,
                    Title = "Gap",
                    Rationale = "Rationale.",
                    Payload = payload,
                },
            ],
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(source);

        cloned.ProductFindings[0].Payload.Should().BeOfType<Dictionary<string, string>>();
        ((Dictionary<string, string>)cloned.ProductFindings[0].Payload!)["key"].Should().Be("value");
    }

    [Fact]
    public void Clone_preserves_json_element_product_finding_payload()
    {
        JsonElement payload = JsonSerializer.SerializeToElement(new { key = "value" });
        ClosedLoopReasoningResult source = new()
        {
            ProductFindings =
            [
                new Finding
                {
                    FindingId = "finding-json",
                    FindingType = "gap",
                    Category = "security",
                    EngineType = "specialist",
                    Severity = FindingSeverity.Error,
                    Title = "Gap",
                    Rationale = "Rationale.",
                    Payload = payload,
                },
            ],
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(source);

        cloned.ProductFindings[0].Payload.Should().BeOfType<JsonElement>();
        ((JsonElement)cloned.ProductFindings[0].Payload!).GetProperty("key").GetString().Should().Be("value");
    }

    [Fact]
    public void Clone_preserves_and_isolates_metadata_on_diff_models_without_elements()
    {
        ArchitectureModelDiff sourceDiff = new()
        {
            BeforeModel = new()
            {
                ModelId = "before",
                RunId = "run",
                DeclaredPriorities = ["Reliability"],
                FramingAnswers = new(StringComparer.OrdinalIgnoreCase) { ["boundary"] = "Service only" },
            },
            AfterModel = new()
            {
                ModelId = "after",
                RunId = "run",
                IsProvisionalSynthesis = true,
                DeclaredPriorities = ["Cost"],
            },
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(new() { ModelDiffs = [sourceDiff] });
        ArchitectureModelDiff actual = Assert.Single(cloned.ModelDiffs);

        Assert.NotSame(sourceDiff.BeforeModel, actual.BeforeModel);
        Assert.NotSame(sourceDiff.AfterModel, actual.AfterModel);
        actual.BeforeModel.Should().BeEquivalentTo(sourceDiff.BeforeModel);
        actual.AfterModel.Should().BeEquivalentTo(sourceDiff.AfterModel);
        Assert.Empty(actual.BeforeModel.Elements);
        Assert.Empty(actual.AfterModel.Elements);
        Assert.Equal("Service only", actual.BeforeModel.FramingAnswers["BOUNDARY"]);

        actual.BeforeModel.FramingAnswers["boundary"] = "Changed";
        actual.AfterModel.DeclaredPriorities.Clear();
        Assert.Equal("Service only", sourceDiff.BeforeModel.FramingAnswers["boundary"]);
        Assert.Equal("Cost", Assert.Single(sourceDiff.AfterModel.DeclaredPriorities));
    }

    [Fact]
    public void Clone_preserves_cache_hit_flag_and_reuse_reason()
    {
        ClosedLoopReasoningResult source = new()
        {
            CacheHit = true,
            CacheReuseReason = "dependency-manifest-match",
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(source);

        cloned.CacheHit.Should().BeTrue();
        cloned.CacheReuseReason.Should().Be("dependency-manifest-match");
    }

    [Fact]
    public void Clone_isolates_model_elements_from_caller_mutation()
    {
        ClosedLoopReasoningResult source = new()
        {
            Model = new ArchitectureKnowledgeModel
            {
                ModelId = "model-1",
                RunId = "run-1",
                Elements =
                [
                    new ArchitectureModelElement
                    {
                        ElementId = "el-1",
                        Kind = ArchitectureElementKind.Component,
                        Name = "API",
                    },
                ],
            },
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(source);

        cloned.Model.Elements.Should().NotBeSameAs(source.Model.Elements);
        source.Model.Elements.Add(new ArchitectureModelElement { ElementId = "el-2", Name = "Worker" });
        cloned.Model.Elements.Should().HaveCount(1);
    }

    [Fact]
    public void Clone_deep_copies_icloneable_payload_instead_of_using_shallow_clone()
    {
        ShallowClonePayload payload = new() { Value = "original" };
        ClosedLoopReasoningResult source = new()
        {
            ProductFindings =
            [
                new Finding
                {
                    FindingId = "finding-cloneable",
                    FindingType = "gap",
                    Category = "security",
                    EngineType = "specialist",
                    Severity = FindingSeverity.Error,
                    Title = "Gap",
                    Rationale = "Rationale.",
                    Payload = payload,
                },
            ],
        };

        ClosedLoopReasoningResult cloned = ClosedLoopReasoningResultCloner.Clone(source);

        cloned.ProductFindings[0].Payload.Should().BeOfType<ShallowClonePayload>();
        cloned.ProductFindings[0].Payload.Should().NotBeSameAs(payload);
        ((ShallowClonePayload)cloned.ProductFindings[0].Payload!).Value.Should().Be("original");
    }

    [Fact]
    public void Clone_keeps_recommendation_estimates_independent_between_readers()
    {
        ClosedLoopReasoningResult source = new()
        {
            Recommendations =
            [
                new()
                {
                    Effort = new()
                    {
                        Band = "Medium",
                        BasisNotes = "Team reviewed.",
                        ImplementationEstimateAvailable = true,
                    },
                    RiskReduction = new()
                    {
                        Level = "Moderate",
                        ScenarioNotes = "Queue load.",
                    },
                },
            ],
        };

        ArchitectureRecommendation first = ClosedLoopReasoningResultCloner.Clone(source).Recommendations[0];
        ArchitectureRecommendation second = ClosedLoopReasoningResultCloner.Clone(source).Recommendations[0];
        first.Effort.Band = "High";
        first.Effort.BasisNotes = "Changed.";
        first.Effort.ImplementationEstimateAvailable = false;
        first.RiskReduction.Level = "Low";
        first.RiskReduction.ScenarioNotes = null;

        Assert.Equal("Medium", source.Recommendations[0].Effort.Band);
        Assert.Equal("Moderate", source.Recommendations[0].RiskReduction.Level);
        Assert.Equal("Medium", second.Effort.Band);
        Assert.Equal("Team reviewed.", second.Effort.BasisNotes);
        Assert.True(second.Effort.ImplementationEstimateAvailable);
        Assert.Equal("Moderate", second.RiskReduction.Level);
        Assert.Equal("Queue load.", second.RiskReduction.ScenarioNotes);
    }

    private sealed class ShallowClonePayload : ICloneable
    {
        public string Value { get; set; } = string.Empty;

        public object Clone() => this;
    }
}
