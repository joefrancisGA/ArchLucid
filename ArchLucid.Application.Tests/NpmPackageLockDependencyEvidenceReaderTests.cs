using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class NpmPackageLockDependencyEvidenceReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReadsDeclaredAndResolvedEvidenceFromLockfileV3()
    {
        const string json = """
            {"lockfileVersion":3,"packages":{
              "":{"dependencies":{"left-pad":"1.2.3"}},
              "node_modules/left-pad":{"version":"1.2.3","resolved":"https://registry.npmjs.org/left-pad/-/left-pad-1.2.3.tgz"}
            }}
            """;
        var result = NpmPackageLockDependencyEvidenceReader.Read(json, "ci-cache-17", Now.AddDays(-30));
        Assert.True(result.Complete);
        Assert.Contains(result.Observations, row =>
            row.Kind == DependencyEvidenceKind.Declared && row.Package == "left-pad" && row.Version == "1.2.3");
        Assert.Contains(result.Observations, row =>
            row.Kind == DependencyEvidenceKind.Resolved && row.Package == "left-pad" && row.Version == "1.2.3");
    }

    [Fact]
    public void RangeDeclaredDependencyKeepsInventoryIncomplete()
    {
        const string json = """
            {"lockfileVersion":3,"packages":{"":{"dependencies":{"left-pad":"^1.2.3"}}}}
            """;
        var result = NpmPackageLockDependencyEvidenceReader.Read(json, "ci-cache-18", Now);
        Assert.False(result.Complete);
        Assert.Empty(result.Observations);
    }
}
