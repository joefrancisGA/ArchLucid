using System.Text.Json;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-156 slice 1 — produce product receipts by executing FND-151–155 over symbolic worlds.</summary>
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
            string worldId = world.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("World id required.");

            Fnd156StatefulAuthorizationWorldReceipt worldReceipt = new() { WorldId = worldId };

            foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
            {
                worldReceipt.Frames.Add(ProduceFrameReceipt(world, frame));
            }

            receipt.Worlds.Add(worldReceipt);
        }

        return receipt;
    }

    public static Fnd156StatefulAuthorizationFrameReceipt ProduceFrameReceipt(
        JsonElement world,
        JsonElement frame)
    {
        string frameId = frame.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Frame id required.");

        int budget = frame.GetProperty("budget").GetInt32();
        bool coverage = frame.GetProperty("coverage").GetBoolean();
        string goalNodeId = world.GetProperty("goal").GetString()
            ?? throw new InvalidOperationException("World goal required.");

        if (!coverage)
        {
            return new Fnd156StatefulAuthorizationFrameReceipt
            {
                Id = frameId,
                Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown,
                Reason = "coverage",
                Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold,
                ExpandedStates = 0,
                Reused = false,
            };
        }

        AttackerSecurityStateTraceResponse trace = BuildTrace(world, frame);
        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId, budget);

        return MapFrameReceipt(frameId, reachability);
    }

    private static AttackerSecurityStateTraceResponse BuildTrace(JsonElement world, JsonElement frame)
    {
        JsonElement initial = world.GetProperty("initial");
        string scopeKey = frame.GetProperty("transitions")[0].GetProperty("scope").GetString() ?? "reviewed-fixture";

        AttackerSecurityStateTraceResponse trace = new()
        {
            PathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            SnapshotId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            InitialState = new AttackerSecurityStateSnapshot
            {
                NodeId = initial.GetProperty("node").GetString() ?? string.Empty,
                PrincipalId = initial.GetProperty("principal").GetString() ?? string.Empty,
                Tick = initial.GetProperty("tick").GetInt32(),
                PermitUntilTick = initial.GetProperty("permitUntil").GetInt32(),
            },
        };

        foreach (JsonElement edge in frame.GetProperty("transitions").EnumerateArray())
        {
            trace.Transitions.Add(MapTransition(edge, scopeKey));
        }

        return trace;
    }

    private static AttackerSecurityStateTransition MapTransition(JsonElement edge, string scopeKey) =>
        new()
        {
            TransitionId = edge.GetProperty("id").GetString() ?? string.Empty,
            FromNodeId = edge.GetProperty("from").GetString() ?? string.Empty,
            ToNodeId = edge.GetProperty("to").GetString() ?? string.Empty,
            PrincipalId = edge.GetProperty("principal").GetString() ?? string.Empty,
            NextPrincipalId = edge.GetProperty("nextPrincipal").GetString() ?? string.Empty,
            ScopeKey = scopeKey,
            EvidenceKind = edge.GetProperty("evidence").GetString() ?? AttackerSecurityStateEvidenceKind.Missing,
            ConditionKind = edge.GetProperty("condition").GetString() ?? AttackerSecurityStateConditionKind.Unknown,
            ValidFromTick = edge.GetProperty("begin").GetInt32(),
            ValidToTick = edge.GetProperty("end").GetInt32(),
            RequiresPermit = edge.GetProperty("needsPermit").GetBoolean(),
            GrantUntilTick = edge.GetProperty("grantUntil").GetInt32(),
            IndividualHopConfidence = string.Equals(
                edge.GetProperty("individualConfidence").GetString(),
                "confirmed",
                StringComparison.OrdinalIgnoreCase)
                ? "Confirmed"
                : "Inferred",
        };

    private static Fnd156StatefulAuthorizationFrameReceipt MapFrameReceipt(
        string frameId,
        AttackerSecurityStateBoundedReachabilityResponse reachability)
    {
        AttackerSecurityStatePathFeasibilityResponse? feasibility = reachability.PathFeasibility;

        if (feasibility is null)
        {
            return new Fnd156StatefulAuthorizationFrameReceipt
            {
                Id = frameId,
                Status = AttackerSecurityStatePathFeasibilityStatusKind.Unknown,
                Reason = reachability.IncompleteReasonCode ?? "coverage",
                Gate = AttackerSecurityStatePathFeasibilityGateKind.Withhold,
                ExpandedStates = reachability.ExpandedStateCount,
                Reused = reachability.ReusedStateCount > 0,
            };
        }

        string status = MapStatus(feasibility.Status);
        string reason = MapReason(feasibility.ReasonCode, reachability);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        Fnd156StatefulAuthorizationFrameReceipt receipt = new()
        {
            Id = frameId,
            Status = status,
            Reason = reason,
            Gate = authority.ReportingGate,
            ExpandedStates = reachability.ExpandedStateCount,
            Reused = reachability.ReusedStateCount > 0,
        };

        if (string.Equals(status, AttackerSecurityStatePathFeasibilityStatusKind.Feasible, StringComparison.Ordinal))
        {
            receipt.Witness = feasibility.Witness.Select(step => new Fnd156StatefulAuthorizationWitnessState
            {
                Via = step.ViaTransitionId,
                Node = step.NodeId,
                Principal = step.PrincipalId,
                Tick = step.Tick,
                PermitUntil = step.PermitUntilTick,
            }).ToList();
        }

        return receipt;
    }

    private static string MapStatus(string feasibilityStatus) =>
        feasibilityStatus switch
        {
            AttackerSecurityStatePathFeasibilityStatusKind.Feasible => AttackerSecurityStatePathFeasibilityStatusKind.Feasible,
            AttackerSecurityStatePathFeasibilityStatusKind.Infeasible => AttackerSecurityStatePathFeasibilityStatusKind.Infeasible,
            AttackerSecurityStatePathFeasibilityStatusKind.Inconclusive => AttackerSecurityStatePathFeasibilityStatusKind.Unknown,
            _ => AttackerSecurityStatePathFeasibilityStatusKind.Unknown,
        };

    private static string MapReason(
        string feasibilityReason,
        AttackerSecurityStateBoundedReachabilityResponse reachability)
    {
        if (!reachability.SearchComplete && string.Equals(reachability.IncompleteReasonCode, "budget", StringComparison.Ordinal))
        {
            return "budget";
        }

        return feasibilityReason switch
        {
            "verified-model" => "verified-model",
            "no-compatible-state" => "no-compatible-state",
            "conditional" => "conditional",
            "coverage" => "coverage",
            _ => "conditional",
        };
    }
}