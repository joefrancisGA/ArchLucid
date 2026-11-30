using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OciImageIndexDependencyEvidenceReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReadsImageVersionFromOciIndexAnnotations()
    {
        const string json = """
            {"manifests":[{"annotations":{"org.opencontainers.image.ref.name":"mcr.microsoft.com/dotnet/sdk:8.0.404","org.opencontainers.image.version":"8.0.404"}}]}
            """;
        var result = OciImageIndexDependencyEvidenceReader.Read(json, "registry-cache-4", Now);
        Assert.True(result.Complete);
        Assert.Equal(DependencyEvidenceKind.Installed, Assert.Single(result.Observations).Kind);
    }
}
