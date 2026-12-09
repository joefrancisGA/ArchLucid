using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;

/// <summary>Extra validation when evidence references declare untrusted AI workload influence (FND-190).</summary>
public static class SecurityAssetAssertionDeclaredInfluenceGuard
{
    public static bool TryValidateAiInfluenceTarget(
        string? evidenceReference,
        string? cloudResourceType,
        out string? errorMessage)
    {
        if (!AiDeclaredInfluenceEvidenceReference.TryParse(evidenceReference, out _))
        {
            errorMessage = null;

            return true;
        }

        if (string.IsNullOrWhiteSpace(cloudResourceType))
        {
            errorMessage =
                "Declared influence assertions require a cloud resource with a known AI workload type in this project.";

            return false;
        }

        if (!AzureAiWorkloadClassifier.IsAiWorkloadResourceType(cloudResourceType))
        {
            errorMessage = "Declared influence assertions can only target AI workload resources.";

            return false;
        }

        errorMessage = null;

        return true;
    }
}