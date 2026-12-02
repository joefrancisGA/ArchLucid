using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureExtractorSubscriptionDisplayNameTests
{
    // dbo.AzureInventorySnapshots.SubscriptionName is NVARCHAR(256).
    // Keep the oracle independent of the production truncation constant.
    private const int SubscriptionNameStorageUnits = 256;

    [Fact]
    public void Normalize_returns_trimmed_buyer_facing_name()
    {
        AzureExtractorSubscriptionDisplayName.Normalize("  Contoso Production  ").Should().Be("Contoso Production");
    }

    [Fact]
    public void Normalize_returns_null_for_blank_or_guid_values()
    {
        AzureExtractorSubscriptionDisplayName.Normalize(null).Should().BeNull();
        AzureExtractorSubscriptionDisplayName.Normalize("   ").Should().BeNull();
        AzureExtractorSubscriptionDisplayName.Normalize("8aa56f3b-18bc-43ca-ad45-bad9e811d33b").Should().BeNull();
        AzureExtractorSubscriptionDisplayName.Normalize("8aa56f3b18bc43caad45bad9e811d33b").Should().BeNull();
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Normalize_keeps_a_supplementary_character_whole_at_storage_boundary(
        int unitsBeforeLimit, bool includeSupplementaryCharacter)
    {
        string prefix = new('x', SubscriptionNameStorageUnits - unitsBeforeLimit);
        const string supplementaryCharacter = "\U0001F680";

        string? normalized = AzureExtractorSubscriptionDisplayName.Normalize(prefix + supplementaryCharacter + "tail");

        normalized.Should().Be(includeSupplementaryCharacter ? prefix + supplementaryCharacter : prefix);
    }

    [Fact]
    public void Normalize_truncates_to_snapshot_column_length()
    {
        string tooLong = new('x', SubscriptionNameStorageUnits + 8);

        string? normalized = AzureExtractorSubscriptionDisplayName.Normalize(tooLong);

        normalized.Should().NotBeNull();
        normalized!.Length.Should().Be(SubscriptionNameStorageUnits);
    }
}
