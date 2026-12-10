using ArchLucid.Contracts.Persistence.Artifacts;
using ArchLucid.Core.Persistence.Ports;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests;

[Trait("Category", "Unit")]
public sealed class GlobalUsingsPersistenceArtifactsGuardTests
{
    [Fact]
    public void Artifact_bundle_aliases_resolve_to_contract_types()
    {
        typeof(ArtifactBundle).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.ArtifactBundle));
        typeof(ArtifactBundleStatus).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.ArtifactBundleStatus));
        typeof(ArtifactDescriptor).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.ArtifactDescriptor));
        typeof(SynthesizedArtifact).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.SynthesizedArtifact));
        typeof(SynthesizedArtifactGenerationStatus).Should()
            .Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.SynthesizedArtifactGenerationStatus));
        typeof(SynthesisTrace).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.SynthesisTrace));
    }

    [Fact]
    public void Artifact_port_aliases_resolve_to_core_persistence_ports()
    {
        typeof(IArtifactBundleRepository).Should().Be(typeof(ArchLucid.Core.Persistence.Ports.IArtifactBundleRepository));
        typeof(IArtifactSynthesisService).Should().Be(typeof(ArchLucid.Core.Persistence.Ports.IArtifactSynthesisService));
    }
}