using ArchLucid.Contracts.InfraEvidence.DiagramPeel;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class DiagramPeelCatalogDefaultSeedTests
{
    [Theory]
    [InlineData("Microsoft.Network/enterprisePolicies")]
    [InlineData("Microsoft.Web/serverFarms")]
    public void BuildSnapshot_reports_version_six_with_migration_403_disposal_rules(string resourceType)
    {
        DiagramPeelCatalogSnapshot snapshot = DiagramPeelCatalogDefaultSeed.BuildSnapshot();

        snapshot.CatalogVersion.Should().Be(6);
        snapshot.Entries.Should().ContainSingle(entry =>
            entry.ArmResourceType == resourceType && entry.PeelRank == 0 && entry.AlwaysDispose && entry.IsEnabled);
    }
}
