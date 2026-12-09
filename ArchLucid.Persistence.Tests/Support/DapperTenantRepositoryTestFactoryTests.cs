using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Support;

[Trait("Category", "Unit")]
public sealed class DapperTenantRepositoryTestFactoryTests
{
    [Fact]
    public void CreateForSingleCatalogIntegration_throws_when_factory_null()
    {
        Action act = () => DapperTenantRepositoryTestFactory.CreateForSingleCatalogIntegration(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CreateForPerTenantCatalogSameDatabaseIntegration_throws_when_factory_null()
    {
        Action act = () => DapperTenantRepositoryTestFactory.CreateForPerTenantCatalogSameDatabaseIntegration(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}