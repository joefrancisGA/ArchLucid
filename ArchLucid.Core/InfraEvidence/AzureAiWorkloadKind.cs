namespace ArchLucid.Core.InfraEvidence;

/// <summary>Azure inventory resource families treated as AI workloads for agent exposure (FND-185).</summary>
public enum AzureAiWorkloadKind
{
    CognitiveServicesAccount = 0,
    MachineLearningWorkspace = 1,
    AiSearchService = 2,
}