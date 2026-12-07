using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class NoOpSecurityDeclaredConnectionRepositoryTests
{
    [Fact]
    public async Task MarkExpiryProcessedAsync_returns_false_when_no_durable_row_exists()
    {
        NoOpSecurityDeclaredConnectionRepository sut = new();

        bool applied = await sut.MarkExpiryProcessedAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            CancellationToken.None);

        applied.Should().BeFalse();
    }
}