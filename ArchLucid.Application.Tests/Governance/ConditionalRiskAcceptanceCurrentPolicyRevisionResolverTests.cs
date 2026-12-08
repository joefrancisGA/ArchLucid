using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceCurrentPolicyRevisionResolverTests
{
    [Fact]
    public async Task Resolve_returns_policy_pack_pin_hash_hex()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        byte[] hash = [1, 2, 3, 4];

        Mock<IRunPolicyPackPinService> pinService = new(MockBehavior.Strict);
        pinService
            .Setup(row => row.BuildPinAsync(scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(("[]", hash));

        ConditionalRiskAcceptanceCurrentPolicyRevisionResolver resolver = new(pinService.Object);

        string? revision = await resolver.ResolveAsync(scope);

        revision.Should().Be(RunHeaderPinFingerprint.ToHexOrNull(hash));
    }
}