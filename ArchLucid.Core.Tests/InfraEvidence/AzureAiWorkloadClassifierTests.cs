using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureAiWorkloadClassifierTests
{
    [Theory]
    [InlineData("Microsoft.CognitiveServices/accounts", AzureAiWorkloadKind.CognitiveServicesAccount)]
    [InlineData("microsoft.cognitiveservices/accounts", AzureAiWorkloadKind.CognitiveServicesAccount)]
    [InlineData("Microsoft.MachineLearningServices/workspaces", AzureAiWorkloadKind.MachineLearningWorkspace)]
    [InlineData("Microsoft.Search/searchServices", AzureAiWorkloadKind.AiSearchService)]
    public void TryClassify_parent_types(string resourceType, AzureAiWorkloadKind expected)
    {
        bool classified = AzureAiWorkloadClassifier.TryClassify(resourceType, out AzureAiWorkloadKind kind);

        Assert.True(classified);
        Assert.Equal(expected, kind);
    }

    [Theory]
    [InlineData("Microsoft.CognitiveServices/accounts/deployments")]
    [InlineData("Microsoft.Search/searchServices/indexes")]
    [InlineData("Microsoft.MachineLearningServices/workspaces/onlineEndpoints")]
    [InlineData("Microsoft.Storage/storageAccounts")]
    [InlineData(null)]
    [InlineData("")]
    public void TryClassify_rejects_non_workload_types(string? resourceType)
    {
        Assert.False(AzureAiWorkloadClassifier.TryClassify(resourceType, out _));
    }
}