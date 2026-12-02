using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Decisioning.Merge;

public sealed partial class AgentProposalManifestMerger
{
    private static readonly IEqualityComparer<(string SourceId, string TargetId, RelationshipType Type)> RelationshipKeys =
        EqualityComparer<(string SourceId, string TargetId, RelationshipType Type)>.Create(
            static (left, right) => left.Type == right.Type
                && StringComparer.OrdinalIgnoreCase.Equals(left.SourceId, right.SourceId)
                && StringComparer.OrdinalIgnoreCase.Equals(left.TargetId, right.TargetId),
            static key => HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(key.SourceId),
                StringComparer.OrdinalIgnoreCase.GetHashCode(key.TargetId),
                key.Type));

    private static void MergeRelationships(
        GoldenManifest manifest,
        IReadOnlyCollection<ManifestRelationship> relationships,
        DecisionMergeResult output,
        AgentType agentType)
    {
        // Keep endpoint components separate because their ids can contain delimiter characters.
        HashSet<(string SourceId, string TargetId, RelationshipType Type)> existingKeys = new(RelationshipKeys);

        // ReSharper disable once LoopCanBeConvertedToQuery — side effect (HashSet population) prevents safe LINQ conversion.

        foreach (ManifestRelationship r in manifest.Relationships)
            existingKeys.Add(RelationshipKey(r));

        // ReSharper disable once LoopCanBeConvertedToQuery — side effects (trace recording, list and HashSet mutation) prevent safe LINQ conversion.

        foreach (ManifestRelationship relationship in relationships)
        {

            if (string.IsNullOrWhiteSpace(relationship.SourceId) || string.IsNullOrWhiteSpace(relationship.TargetId))
            {
                output.Warnings.Add($"Skipped relationship with blank SourceId or TargetId from {agentType}.");
                continue;
            }

            if (!existingKeys.Add(RelationshipKey(relationship)))
                continue;

            manifest.Relationships.Add(CloneRelationship(relationship));

            DecisionMergeTraceRecorder.AddTrace(
                output,
                manifest.RunId,
                "RelationshipAdded",
                $"Added relationship '{relationship.RelationshipType}' from '{relationship.SourceId}' to '{relationship.TargetId}'.",
                new Dictionary<string, string>
                {
                    ["sourceId"] = relationship.SourceId,
                    ["targetId"] = relationship.TargetId,
                    ["relationshipType"] = relationship.RelationshipType.ToString(),
                    ["agentType"] = agentType.ToString()
                });
        }
    }

    private static (string SourceId, string TargetId, RelationshipType Type) RelationshipKey(ManifestRelationship relationship) =>
        (relationship.SourceId ?? string.Empty, relationship.TargetId ?? string.Empty, relationship.RelationshipType);
}
