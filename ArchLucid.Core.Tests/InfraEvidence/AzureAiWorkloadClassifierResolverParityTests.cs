using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph.Inventory;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureAiWorkloadClassifierResolverParityTests
{
    [Theory]
    [InlineData("Microsoft.CognitiveServices/accounts")]
    [InlineData("Microsoft.MachineLearningServices/workspaces")]
    [InlineData("Microsoft.Search/searchServices")]
    public void Classified_ai_workload_types_have_data_flow_stage(string resourceType)
    {
        bool classified = AzureAiWorkloadClassifier.TryClassify(resourceType, out _);

        Assert.True(classified);
        Assert.False(string.IsNullOrWhiteSpace(AzureInventoryDataFlowStageResolver.Resolve(resourceType, isExternalSource: false)));
    }
}