using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-156 — produce product receipts via bounded symbolic evaluation (FND-151–155 semantics on fixtures).</summary>
public static class Fnd156StatefulAuthorizationPipeline
{
    public static Fnd156StatefulAuthorizationPipelineReceipt Produce(
        JsonElement suiteRoot,
        string suiteSha256,
        string releaseSha,
        string product,
        string mode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suiteSha256);
        ArgumentException.ThrowIfNullOrWhiteSpace(releaseSha);
        ArgumentException.ThrowIfNullOrWhiteSpace(product);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);

        if (suiteRoot.GetProperty("scope").GetString() != Fnd156StatefulAuthorizationPipelineReceipt.ScopeValue)
        {
            throw new InvalidOperationException("Suite scope must be fnd156-synthetic-authorization.");
        }

        Fnd156StatefulAuthorizationPipelineReceipt receipt = new()
        {
            SuiteSha256 = suiteSha256,
            ReleaseSha = releaseSha,
            Product = product,
            Mode = mode,
            PromotionAuthorized = false,
        };

        foreach (JsonElement world in suiteRoot.GetProperty("worlds").EnumerateArray())
        {
            receipt.Worlds.Add(ProduceWorldReceipt(world, mode));
        }

        return receipt;
    }

    public static Fnd156StatefulAuthorizationWorldReceipt ProduceWorldReceipt(JsonElement world, string mode)
    {
        string worldId = world.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("World id required.");

        Fnd156StatefulAuthorizationWorldReceipt worldReceipt = new() { WorldId = worldId };

        Dictionary<string, Fnd156SymbolicTransition> graph = new(StringComparer.Ordinal);
        string? previousExecutionKey = null;
        Fnd156StatefulAuthorizationFrameReceipt? cachedReceipt = null;

        foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
        {
            Dictionary<string, Fnd156SymbolicTransition> resolved =
                Fnd156IncrementalGraphMaterializer.ResolveGraph(frame, mode, ref graph);

            string executionKey = BuildExecutionKey(resolved, frame);
            string frameId = frame.GetProperty("id").GetString() ?? string.Empty;

            if (string.Equals(mode, "incremental", StringComparison.Ordinal)
                && string.Equals(executionKey, previousExecutionKey, StringComparison.Ordinal)
                && cachedReceipt is not null)
            {
                worldReceipt.Frames.Add(CloneReusedFrame(cachedReceipt, frameId));
                continue;
            }

            Fnd156StatefulAuthorizationFrameReceipt evaluated =
                Fnd156SymbolicAuthorizationBoundedEvaluator.EvaluateFrame(world, frame, resolved);

            worldReceipt.Frames.Add(evaluated);
            previousExecutionKey = executionKey;
            cachedReceipt = evaluated;
        }

        return worldReceipt;
    }

    public static string SerializeReceipt(Fnd156StatefulAuthorizationPipelineReceipt receipt) =>
        JsonSerializer.Serialize(receipt, Fnd156StatefulAuthorizationReceiptJson.Options);

    private static string BuildExecutionKey(
        IReadOnlyDictionary<string, Fnd156SymbolicTransition> graph,
        JsonElement frame) =>
        string.Join(
            '|',
            Fnd156SymbolicGraphCanonicalizer.DigestGraph(graph),
            frame.GetProperty("revision").GetString() ?? string.Empty,
            frame.GetProperty("coverage").GetBoolean(),
            frame.GetProperty("budget").GetInt32());

    private static Fnd156StatefulAuthorizationFrameReceipt CloneReusedFrame(
        Fnd156StatefulAuthorizationFrameReceipt source,
        string frameId) =>
        new()
        {
            Id = frameId,
            Status = source.Status,
            Reason = source.Reason,
            Gate = source.Gate,
            Witness = source.Witness.Select(step => new Fnd156StatefulAuthorizationWitnessState
            {
                Via = step.Via,
                Node = step.Node,
                Principal = step.Principal,
                Tick = step.Tick,
                PermitUntil = step.PermitUntil,
            }).ToList(),
            ExpandedStates = 0,
            Reused = true,
        };
}