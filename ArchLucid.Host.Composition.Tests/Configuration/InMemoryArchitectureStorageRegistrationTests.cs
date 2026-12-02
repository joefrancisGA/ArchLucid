using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.Configuration;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Configuration;

[Trait("Category", "Unit")]
public sealed class InMemoryArchitectureStorageRegistrationTests
{
    [Fact]
    public async Task InMemory_architecture_detail_includes_persisted_versions()
    {
        ServiceCollection services = [];
        new InMemoryStorageProviderRegistrar().Register(services, new ConfigurationBuilder().Build());
        using ServiceProvider provider = services.BuildServiceProvider();
        IArchitectureIdentityRepository identities = provider.GetRequiredService<IArchitectureIdentityRepository>();
        IArchitectureVersionRepository versions = provider.GetRequiredService<IArchitectureVersionRepository>();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        ArchitectureIdentityRecord architecture = await identities.CreateAsync(
            scope, "Batch architecture", currentModelId: null, CancellationToken.None);
        ArchitectureVersionRecord version = await versions.CreateAsync(
            scope,
            new ArchitectureVersionRecord
            {
                ArchitectureId = architecture.ArchitectureId,
                VersionNumber = 1,
                ContentHashSha256 = new byte[32],
            },
            CancellationToken.None);

        ArchitectureIdentityDetail? detail = await identities.GetDetailAsync(
            scope, architecture.ArchitectureId, CancellationToken.None);

        detail.Should().NotBeNull();
        detail!.Versions.Should().ContainSingle().Which.ArchitectureVersionId.Should().Be(version.ArchitectureVersionId);
    }

    [Fact]
    public void InMemory_storage_creates_one_architecture_share_repository()
    {
        ServiceCollection services = [];
        new InMemoryStorageProviderRegistrar().Register(services, new ConfigurationBuilder().Build());
        using ServiceProvider provider = services.BuildServiceProvider();

        IArchitectureShareRepository single = provider.GetRequiredService<IArchitectureShareRepository>();
        provider.GetServices<IArchitectureShareRepository>().Should().ContainSingle().Which.Should().BeSameAs(single);
        single.Should().BeOfType<InMemoryArchitectureShareRepository>();
    }
}
