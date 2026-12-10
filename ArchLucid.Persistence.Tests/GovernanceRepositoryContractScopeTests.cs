using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests;

[Trait("Category", "Unit")]
public sealed class GovernanceRepositoryContractScopeTests
{
    [Fact]
    public void AsScopeContext_returns_canonical_contract_triple()
    {
        ScopeContext scope = GovernanceRepositoryContractScope.AsScopeContext();

        scope.TenantId.Should().Be(GovernanceRepositoryContractScope.TenantId);
        scope.WorkspaceId.Should().Be(GovernanceRepositoryContractScope.WorkspaceId);
        scope.ProjectId.Should().Be(GovernanceRepositoryContractScope.ProjectId);
    }
}