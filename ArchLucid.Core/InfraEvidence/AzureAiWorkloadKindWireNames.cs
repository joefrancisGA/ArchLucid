namespace ArchLucid.Core.InfraEvidence;

/// <summary>Wire names for <see cref="AzureAiWorkloadKind"/> on API contracts (FND-185).</summary>
public static class AzureAiWorkloadKindWireNames
{
    public const string CognitiveServicesAccount = "cognitiveServicesAccount";

    public const string MachineLearningWorkspace = "machineLearningWorkspace";

    public const string AiSearchService = "aiSearchService";

    public static string FromKind(AzureAiWorkloadKind kind) => kind switch
    {
        AzureAiWorkloadKind.CognitiveServicesAccount => CognitiveServicesAccount,
        AzureAiWorkloadKind.MachineLearningWorkspace => MachineLearningWorkspace,
        AzureAiWorkloadKind.AiSearchService => AiSearchService,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown AI workload kind."),
    };
}