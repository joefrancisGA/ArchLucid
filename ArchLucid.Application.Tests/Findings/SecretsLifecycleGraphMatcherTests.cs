using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.KnowledgeGraph;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class SecretsLifecycleGraphMatcherTests
{
    [Theory]
    [InlineData("db-secret-backup")]
    [InlineData("backup-db-secret")]
    [InlineData("https://example.invalid/secrets/DB-SECRET_archive")]
    [InlineData("https://example.invalid/secrets/db-secret2")]
    public void TryMatch_rejects_secret_names_inside_other_property_identifiers(string propertyValue)
    {
        SecretsLifecycleGraphMatcher.MatchResult result = SecretsLifecycleGraphMatcher.TryMatch(
            GraphWithReference(propertyValue), "db-secret", string.Empty);

        Assert.False(result.IsReferenced);
        Assert.Null(result.MatchedNodeId);
    }

    [Theory]
    [InlineData("DB-SECRET")]
    [InlineData("https://example.invalid/secrets/db-secret/version")]
    [InlineData("reference: 'db-secret'")]
    public void TryMatch_preserves_complete_property_references(string propertyValue)
    {
        SecretsLifecycleGraphMatcher.MatchResult result = SecretsLifecycleGraphMatcher.TryMatch(
            GraphWithReference(propertyValue), "db-secret", string.Empty);

        Assert.True(result.IsReferenced);
        Assert.Equal("application-node", result.MatchedNodeId);
    }

    private static GraphSnapshot GraphWithReference(string value) => new()
    {
        Nodes =
        [
            new GraphNode
            {
                NodeId = "application-node",
                NodeType = GraphNodeTypes.TopologyResource,
                Properties = new Dictionary<string, string> { ["secretReference"] = value },
            },
        ],
    };
}
