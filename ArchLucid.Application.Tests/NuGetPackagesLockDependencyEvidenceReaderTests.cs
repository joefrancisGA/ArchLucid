using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class NuGetPackagesLockDependencyEvidenceReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReadsResolvedNuGetPackageFromPackagesLockJson()
    {
        const string json = """
            {"version":2,"dependencies":{"net10.0":{"Example.Package":{"type":"Direct","resolved":"1.2.3.0"}}}}
            """;
        var result = NuGetPackagesLockDependencyEvidenceReader.Read(json, "ci-build-33", Now);
        Assert.True(result.Complete);
        var observation = Assert.Single(result.Observations);
        Assert.Equal(DependencyEvidenceKind.Resolved, observation.Kind);
        Assert.Equal("Example.Package", observation.Package);
        Assert.Equal("1.2.3.0", observation.Version);
    }
}
