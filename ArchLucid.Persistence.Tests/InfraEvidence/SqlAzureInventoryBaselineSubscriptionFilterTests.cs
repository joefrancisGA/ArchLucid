using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SqlAzureInventoryBaselineSubscriptionFilterTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("11111111-1111-1111-1111-111111111111", "11111111-1111-1111-1111-111111111111")]
    [InlineData("  11111111-1111-1111-1111-111111111111  ", "11111111-1111-1111-1111-111111111111")]
    public void Normalize_trims_padded_subscription_query_tokens(string? input, string? expected)
    {
        AzureInventoryOptionalSubscriptionFilter.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void List_and_latest_by_kind_trim_subscription_filters_like_snapshot_list()
    {
        string snapshotListSource = ReadRepositorySource("SqlAzureInventorySnapshotRepository.List.cs");
        string baselineSource = ReadRepositorySource("SqlAzureInventoryBaselineRepository.cs");
        string priorSnapshotSource = ReadRepositorySource("SqlAzureInventorySnapshotRepository.PriorSnapshot.cs");

        UsesOptionalSubscriptionNormalize(snapshotListSource).Should().BeTrue(
            "snapshot list is the canonical trim for ?subscriptionId= query strings");
        UsesOptionalSubscriptionNormalize(baselineSource).Should().BeTrue(
            "GET inventory/baselines?subscriptionId= binds the raw query string; padded GUIDs must match snapshot list trim semantics");
        UsesOptionalSubscriptionNormalize(priorSnapshotSource).Should().BeTrue(
            "prior materialized snapshot lookup receives the same subscription token as snapshot list");
    }

    private static bool UsesOptionalSubscriptionNormalize(string source) =>
        source.Contains("AzureInventoryOptionalSubscriptionFilter.Normalize", StringComparison.Ordinal);

    private static string ReadRepositorySource(string fileName)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "ArchLucid.Persistence",
            "InfraEvidence",
            fileName);

        return File.ReadAllText(Path.GetFullPath(path));
    }
}
