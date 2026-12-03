using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Tests.Contracts;

public sealed class InMemoryApprovedArchitectureRegistryRepositoryContractTests
    : ApprovedArchitectureRegistryRepositoryContractTests
{
    protected override IApprovedArchitectureRegistryRepository CreateRepository()
    {
        return new InMemoryApprovedArchitectureRegistryRepository();
    }
}
