using ArchLucid.Host.Composition.Configuration;
using ArchLucid.Persistence.BlobStore;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Configuration;

[Trait("Category", "Unit")]
public sealed class ArchLucidArtifactBlobStoreRegistrarTests
{
    [Fact]
    public void RegisterArtifactLargePayloadBlobStore_unknown_provider_throws()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ArtifactLargePayloadOptions.SectionName}:BlobProvider"] = "NotARealProvider",
            })
            .Build();
        ServiceCollection services = new();

        Action act = () => ArchLucidArtifactBlobStoreRegistrar.RegisterArtifactLargePayloadBlobStore(services, configuration);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*BlobProvider 'NotARealProvider' is not supported*");
    }

    [Fact]
    public void RegisterArtifactLargePayloadBlobStore_none_registers_null_blob_store()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ArtifactLargePayloadOptions.SectionName}:BlobProvider"] = "None",
            })
            .Build();
        ServiceCollection services = new();

        ArchLucidArtifactBlobStoreRegistrar.RegisterArtifactLargePayloadBlobStore(services, configuration);

        ServiceProvider provider = services.BuildServiceProvider();
        provider.GetRequiredService<IArtifactBlobStore>().Should().BeOfType<NullArtifactBlobStore>();
    }
}
