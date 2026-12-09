using System.Text.Json.Nodes;

using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps architecture-run receipts to FND-145 harness wire header fields for offline compare tooling.</summary>
public static class SystemicRemediationAssuranceReceiptHarnessWireMapper
{
    public static JsonObject ToWireObject(
        SystemicRemediationAssuranceReceiptResponse receipt,
        string suiteSha256,
        string releaseSha)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        if (!IsSha256(suiteSha256) || !IsRevisionSha(releaseSha))
        {
            throw new ArgumentException("suiteSha256 and releaseSha must be pinned harness identifiers.");
        }

        JsonArray worlds = [];

        foreach (SystemicRemediationAssuranceWorldReceipt world in receipt.Worlds)
        {
            JsonObject attribution = new();

            foreach (KeyValuePair<string, string> entry in world.Attribution)
            {
                attribution[entry.Key] = entry.Value;
            }
            JsonArray checkpoints = [];

            foreach (SystemicRemediationAssuranceCheckpointReceipt checkpoint in world.Checkpoints)
            {
                JsonObject instances = [];

                foreach (KeyValuePair<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> decision in checkpoint.Instances)
                {
                    instances[decision.Key] = new JsonObject
                    {
                        ["state"] = decision.Value.State,
                        ["milestones"] = new JsonArray(decision.Value.Milestones.Select(static milestone => (JsonNode)milestone).ToArray()),
                    };
                }

                checkpoints.Add(new JsonObject
                {
                    ["at"] = checkpoint.At,
                    ["instances"] = instances,
                });
            }

            worlds.Add(new JsonObject
            {
                ["worldId"] = world.WorldId,
                ["attribution"] = attribution,
                ["plan"] = new JsonObject
                {
                    ["selected"] = new JsonArray(world.Plan?.Selected.Select(static id => (JsonNode)id).ToArray() ?? []),
                    ["coveredInstances"] = new JsonArray(world.Plan?.CoveredInstances.Select(static id => (JsonNode)id).ToArray() ?? []),
                    ["benefit"] = world.Plan?.Benefit ?? 0,
                },
                ["checkpoints"] = checkpoints,
            });
        }

        return new JsonObject
        {
            ["schemaVersion"] = receipt.SchemaVersion,
            ["scope"] = receipt.Scope,
            ["suiteSha256"] = suiteSha256.ToLowerInvariant(),
            ["releaseSha"] = releaseSha.ToLowerInvariant(),
            ["product"] = receipt.Product,
            ["worlds"] = worlds,
        };
    }

    private static bool IsSha256(string value) =>
        value is { Length: 64 } && value.All(static c => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');

    private static bool IsRevisionSha(string value) =>
        value is { Length: 40 } && value.All(static c => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');
}