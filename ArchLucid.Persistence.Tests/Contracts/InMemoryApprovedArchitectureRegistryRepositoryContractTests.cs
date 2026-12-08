using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Tests.Contracts;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InMemoryApprovedArchitectureRegistryRepositoryContractTests
    : ApprovedArchitectureRegistryRepositoryContractTests
{
    protected override IApprovedArchitectureRegistryRepository CreateRepository()
    {
        return new InMemoryApprovedArchitectureRegistryRepository();
    }
}
