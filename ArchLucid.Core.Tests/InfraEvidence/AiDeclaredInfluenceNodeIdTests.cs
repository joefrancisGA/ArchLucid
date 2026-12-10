using ArchLucid.Core.InfraEvidence;

using Xunit;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AiDeclaredInfluenceNodeIdTests
{
    [Fact]
    public void Format_builds_stable_declared_source_node_id()
    {
        string nodeId = AiDeclaredInfluenceNodeId.Format("Public Web Corpus");

        Assert.Equal("influence://declared-source/public-web-corpus", nodeId);
    }
}