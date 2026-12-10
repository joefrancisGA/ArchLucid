using ArchLucid.Contracts.Persistence.Artifacts;

using FluentAssertions;

namespace ArchLucid.Provenance.Tests;

[Trait("Category", "Unit")]
public sealed class GlobalUsingsPersistenceArtifactsGuardTests
{
    [Fact]
    public void SynthesizedArtifact_alias_resolves_to_contract_type()
    {
        typeof(SynthesizedArtifact).Should().Be(typeof(ArchLucid.Contracts.Persistence.Artifacts.SynthesizedArtifact));
    }
}