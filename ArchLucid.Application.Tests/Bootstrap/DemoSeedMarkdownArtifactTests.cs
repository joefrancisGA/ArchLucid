using ArchLucid.Application.Bootstrap;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Bootstrap;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DemoSeedMarkdownArtifactTests
{
    [Theory]
    [InlineData("created", "\n\n**System:**")]
    [InlineData("tour", "\n\n**Subject system:**")]
    [InlineData("regulated", "\n\nInvoke architecture review board export")]
    public void Synthetic_markdown_artifacts_contain_actual_paragraph_boundaries(string sample, string boundary)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        Guid bundleId = Guid.NewGuid();

        string content = sample switch
        {
            "created" => CreatedSampleWorkspaceSeed.BuildArtifactBundle(scope, runId, manifestId, bundleId).Artifacts.Single().Content,
            "tour" => NorthwindTourWorkspaceSeed.BuildArtifactBundle(scope, runId, manifestId, bundleId).Artifacts.Single().Content,
            "regulated" => MeridianAlpineWorkspaceSeed.BuildArtifactBundle(scope, runId, manifestId, bundleId).Artifacts.Single().Content,
            _ => throw new ArgumentOutOfRangeException(nameof(sample)),
        };

        Assert.Contains(boundary, content, StringComparison.Ordinal);
        Assert.DoesNotContain(@"\n", content, StringComparison.Ordinal);
    }
}
