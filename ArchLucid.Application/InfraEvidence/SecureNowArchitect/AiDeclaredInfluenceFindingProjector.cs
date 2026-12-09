using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Tags privilege findings that combine declared untrusted influence with AI identity reach (FND-190).</summary>
public static class AiDeclaredInfluenceFindingProjector
{
    public static void ApplyToPrivilegePath(
        IDictionary<string, string?> metadata,
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AiDeclaredInfluenceBinding> declaredInfluenceBindings)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(declaredInfluenceBindings);

        if (!AiDeclaredInfluenceExposureMatcher.TryResolveBinding(
                candidate,
                snapshot,
                declaredInfluenceBindings,
                out AiDeclaredInfluenceBinding? binding)
            || binding is null)
        {
            return;
        }

        metadata[SecureNowArchitectConstants.AiDeclaredInfluenceExposureMetadataKey] = "true";
        metadata[SecureNowArchitectConstants.AiDeclaredInfluenceSourceLabelMetadataKey] = binding.SourceLabel;
    }
}