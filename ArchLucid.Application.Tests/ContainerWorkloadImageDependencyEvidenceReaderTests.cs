using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ContainerWorkloadImageDependencyEvidenceReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReadsInstalledImagePinsFromAuthorizedPodManifest()
    {
        const string json = """
            {"apiVersion":"v1","kind":"Pod","spec":{"containers":[{"name":"app","image":"mcr.microsoft.com/dotnet/sdk:8.0.404"}]}}
            """;
        var result = ContainerWorkloadImageDependencyEvidenceReader.Read(json, "deploy-9", Now.AddHours(-6));
        Assert.True(result.Complete);
        var observation = Assert.Single(result.Observations);
        Assert.Equal(DependencyEvidenceKind.Installed, observation.Kind);
        Assert.Equal("docker", observation.Ecosystem);
        Assert.Equal("8.0.404", observation.Version);
    }

    [Fact]
    public void DigestPinnedImagesDoNotEstablishVersionEvidence()
    {
        const string json = """
            {"spec":{"containers":[{"image":"docker.io/library/node@sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}]}}
            """;
        var result = ContainerWorkloadImageDependencyEvidenceReader.Read(json, "deploy-10", Now);
        Assert.False(result.Complete);
        Assert.Empty(result.Observations);
    }
}
