using System.Text;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Persistence.ArchitectureIntelligence;
using ArchLucid.Persistence.Connections;

using Moq;

namespace ArchLucid.Persistence.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ArchitectureIntelligenceSourceOffloadTests
{
    [Theory]
    [InlineData(0xFF, 0x00, 0x00, true)]
    [InlineData(0xEF, 0xBB, 0xBF, true)]
    [InlineData(0x61, 0x61, 0x61, false)]
    public async Task SaveSourceAsync_does_not_offload_ineligible_bytes(
        int first,
        int second,
        int third,
        bool canWrite)
    {
        byte[] content = new byte[300_000];
        Array.Fill(content, (byte)'x');
        content[0] = (byte)first;
        content[1] = (byte)second;
        content[2] = (byte)third;
        CancellationToken ct = CancellationToken.None;
        Mock<IArtifactBlobStore> blobs = new();
        blobs.SetupGet(store => store.CanWrite).Returns(canWrite);
        blobs.Setup(store => store.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), ct))
            .ReturnsAsync("memory://source");

        await SaveUntilDatabaseBoundaryAsync(content, blobs.Object, ct);

        blobs.Verify(
            store => store.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), ct),
            Times.Never);
    }

    [Fact]
    public async Task SaveSourceAsync_offloads_large_lossless_utf8_when_enabled()
    {
        string text = new('é', 150_000);
        byte[] content = Encoding.UTF8.GetBytes(text);
        CancellationToken ct = CancellationToken.None;
        Mock<IArtifactBlobStore> blobs = new();
        blobs.SetupGet(store => store.CanWrite).Returns(true);
        blobs.Setup(store => store.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), text, ct))
            .ReturnsAsync("memory://source");

        await SaveUntilDatabaseBoundaryAsync(content, blobs.Object, ct);

        blobs.Verify(store => store.WriteAsync("architecture-intelligence", It.IsAny<string>(), text, ct), Times.Once);
    }

    private static async Task SaveUntilDatabaseBoundaryAsync(byte[] content, IArtifactBlobStore blobs, CancellationToken ct)
    {
        Mock<ISqlConnectionFactory> factory = new();
        factory.Setup(connection => connection.CreateOpenConnectionAsync(ct))
            .ThrowsAsync(new DatabaseBoundaryReachedException());
        DapperArchitectureIntelligencePersistence repository = new(factory.Object, blobs);
        ImmutableSourceArtifact artifact = new()
        {
            ArtifactId = "test-source",
            TenantId = Guid.NewGuid().ToString(),
            ContentType = "application/octet-stream",
        };

        await Assert.ThrowsAsync<DatabaseBoundaryReachedException>(
            () => repository.SaveSourceAsync(artifact, content, ct));
    }

    private sealed class DatabaseBoundaryReachedException : Exception;
}
