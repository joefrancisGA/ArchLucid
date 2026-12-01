using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Contracts.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class FindingEnumJsonConverterWriteTests
{
    [Fact]
    public void Severity_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new EvalCorpusFindingSeverityJsonConverter());

    [Fact]
    public void Confidence_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new FindingConfidenceLevelJsonConverter());

    [Fact]
    public void Classification_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new FindingClassificationJsonConverter());

    [Fact]
    public void Enforcement_tier_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new FindingEnforcementTierJsonConverter());

    [Fact]
    public void Human_review_status_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new FindingHumanReviewStatusJsonConverter());

    [Fact]
    public void Treatment_round_trips_defined_values_and_rejects_undefined_value() =>
        AssertWriteContract(new FindingTreatmentJsonConverter());

    private static void AssertWriteContract<TEnum>(JsonConverter<TEnum> converter)
        where TEnum : struct, Enum
    {
        JsonSerializerOptions options = new() { Converters = { converter } };

        foreach (TEnum value in Enum.GetValues<TEnum>())
        {
            string json = JsonSerializer.Serialize(value, options);
            Assert.Equal($"\"{value}\"", json);
            Assert.Equal(value, JsonSerializer.Deserialize<TEnum>(json, options));
        }

        int ordinal = 0;
        TEnum undefined = (TEnum)Enum.ToObject(typeof(TEnum), ordinal);
        while (Enum.IsDefined(undefined))
        {
            undefined = (TEnum)Enum.ToObject(typeof(TEnum), ++ordinal);
        }

        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(undefined, options));
    }
}
