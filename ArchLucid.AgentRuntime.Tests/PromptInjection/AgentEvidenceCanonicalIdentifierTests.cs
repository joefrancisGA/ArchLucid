using ArchLucid.AgentRuntime.PromptInjection;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Requests;

using FluentAssertions;

namespace ArchLucid.AgentRuntime.Tests.PromptInjection;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentEvidenceCanonicalIdentifierTests
{
    [Theory]
    [InlineData("1234567890abcdef1234567890ABCDEF", true)]
    [InlineData("1234567890abcdef1234567890ABCDEZ", false)]
    public async Task SanitizeAsync_preserves_only_canonical_evidence_package_keys(string id, bool canonical)
    {
        AgentEvidencePackage evidence = new() { EvidencePackageId = id };
        AgentEvidenceUntrustedInputSanitizer sut = new();

        await sut.SanitizeAsync(evidence, new ArchitectureRequest(), CancellationToken.None);

        if (canonical)
            evidence.EvidencePackageId.Should().Be(id);
        else
            evidence.EvidencePackageId.Should().Be($"<untrusted_input>{id}</untrusted_input>");
    }
}
