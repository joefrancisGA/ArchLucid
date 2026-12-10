using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

using static ArchLucid.Application.Tests.InfraEvidence.AttackerSecurityStatePathFeasibilityValidatorTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
/// Pins FND-151–155 whole-path semantics to FND-156 seed-frame expectations in
/// <c>tests/assurance/fnd156/symbolic-worlds.json</c> (no fixture mutation).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateFnd156SeedFrameAlignmentTests
{
    private static readonly string FixturePath = Path.Combine(
        FindRepoRoot(),
        "tests",
        "assurance",
        "fnd156",
        "symbolic-worlds.json");

    public static IEnumerable<object[]> LinearCoveragePathFeasibilityFrames()
    {
        foreach (SeedFrameRef frame in EnumerateLinearCoverageFrames(includeBudgetFrames: false))
        {
            yield return [frame.WorldId, frame.FrameId];
        }
    }

    public static IEnumerable<object[]> LinearCoverageBudgetFrames()
    {
        foreach (SeedFrameRef frame in EnumerateLinearCoverageFrames(includeBudgetFrames: true))
        {
            if (frame.Budget is int budget)
            {
                yield return [frame.WorldId, frame.FrameId, budget];
            }
        }
    }

    public static IEnumerable<object[]> BranchingWitnessFrames()
    {
        foreach (SeedFrameRef frame in EnumerateBranchingWitnessFrames())
        {
            yield return [frame.WorldId, frame.FrameId];
        }
    }

    [Theory]
    [MemberData(nameof(LinearCoveragePathFeasibilityFrames))]
    public void Path_feasibility_matches_fnd156_seed_frame_expected(string worldId, string frameId)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStatePathFeasibilityResponse feasibility =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goal);

        feasibility.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(expected.Status);
        feasibility.ReasonCode.Should().Be(expected.Reason);
        feasibility.Gate.Should().Be(expected.Gate);
    }

    [Theory]
    [MemberData(nameof(BranchingWitnessFrames))]
    public void Branching_witness_path_feasibility_matches_fnd156_seed_frame(string worldId, string frameId)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildBranchingWitnessTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStatePathFeasibilityResponse feasibility =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goal);

        feasibility.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(expected.Status);
        feasibility.ReasonCode.Should().Be(expected.Reason);
        feasibility.Gate.Should().Be(expected.Gate);
    }

    [Theory]
    [MemberData(nameof(BranchingWitnessFrames))]
    public void Branching_witness_bounded_search_matches_fnd156_feasibility_expectation(string worldId, string frameId)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildBranchingWitnessTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goal, maxExpansions: 64);

        reachability.AuthorizesExecution.Should().BeFalse();
        reachability.SearchComplete.Should().BeTrue();
        reachability.PathFeasibility!.Status.Should().Be(expected.Status);
        reachability.PathFeasibility!.ReasonCode.Should().Be(expected.Reason);
    }

    [Theory]
    [MemberData(nameof(BranchingWitnessFrames))]
    public void Branching_witness_authority_gate_matches_fnd156_seed_frame(string worldId, string frameId)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildBranchingWitnessTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goal, maxExpansions: 64);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.AuthorizesExecution.Should().BeFalse();
        authority.PathFeasibilityStatus.Should().Be(expected.Status);
        authority.ReasonCode.Should().Be(expected.Reason);
        authority.ReportingGate.Should().Be(expected.Gate);
        authority.SuppressAuthoritativeExposureClaims.Should().BeFalse();
    }

    [Theory]
    [InlineData("verified-handoff", "known-handoff")]
    public void Bounded_reachability_and_authority_align_with_fnd156_feasible_seed_frame(
        string worldId,
        string frameId)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goal, maxExpansions: 64);

        reachability.AuthorizesExecution.Should().BeFalse();
        reachability.SearchComplete.Should().BeTrue();
        reachability.PathFeasibility!.Status.Should().Be(expected.Status);
        reachability.PathFeasibility!.ReasonCode.Should().Be(expected.Reason);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.AuthorizesExecution.Should().BeFalse();
        authority.ReportingGate.Should().Be(expected.Gate);
        authority.SuppressAuthoritativeExposureClaims.Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(LinearCoverageBudgetFrames))]
    public void Bounded_reachability_matches_fnd156_budget_seed_frame(
        string worldId,
        string frameId,
        int maxExpansions)
    {
        (AttackerSecurityStateTraceResponse trace, Fnd156ExpectedFrame expected, string goal) =
            BuildTraceFromSeedFrame(worldId, frameId);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goal, maxExpansions);

        reachability.AuthorizesExecution.Should().BeFalse();
        reachability.SearchComplete.Should().BeFalse();
        reachability.IncompleteReasonCode.Should().Be("budget");
        reachability.PathFeasibility!.Status.Should().Be(expected.Status);
        reachability.PathFeasibility!.ReasonCode.Should().Be(expected.Reason);
        reachability.PathFeasibility!.Gate.Should().Be(expected.Gate);
    }

    [Fact]
    public void Inventory_style_unknown_condition_trace_matches_fnd156_unchecked_condition_seed()
    {
        Fnd156ExpectedFrame seedExpected = LoadExpectedFrame("conditional-or-denied", "unchecked-condition");

        AttackerSecurityStateTransition secondHop = SymbolicTraceBuilder.Transition(
            "privilege",
            "station",
            "done",
            "CustomRole",
            "CustomRole");
        secondHop.ConditionKind = AttackerSecurityStateConditionKind.Unknown;

        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "CustomRole",
            transitions:
            [
                SymbolicTraceBuilder.Transition(
                    "role",
                    "start",
                    "station",
                    "CustomRole",
                    "CustomRole"),
                secondHop,
            ]);

        AttackerSecurityStatePathFeasibilityResponse feasibility =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goalNodeId: "done");

        feasibility.Status.Should().Be(seedExpected.Status);
        feasibility.ReasonCode.Should().Be(seedExpected.Reason);
        feasibility.Gate.Should().Be(seedExpected.Gate);
        feasibility.AuthorizesExecution.Should().BeFalse();
    }

    private readonly record struct Fnd156ExpectedFrame(string Status, string Reason, string Gate);

    private readonly record struct SeedFrameRef(string WorldId, string FrameId, int? Budget);

    /// <summary>
    /// Frames excluded from automated linear alignment (branching graph, coverage-off, or known vocabulary drift).
    /// </summary>
    private static readonly HashSet<string> ExcludedFrameKeys = [];

    private static IEnumerable<SeedFrameRef> EnumerateBranchingWitnessFrames()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(FixturePath));

        foreach (JsonElement world in document.RootElement.GetProperty("worlds").EnumerateArray())
        {
            string worldId = world.GetProperty("id").GetString() ?? string.Empty;
            string initialNode = world.GetProperty("initial").GetProperty("node").GetString() ?? string.Empty;

            foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
            {
                string frameId = frame.GetProperty("id").GetString() ?? string.Empty;
                string frameKey = $"{worldId}|{frameId}";

                if (ExcludedFrameKeys.Contains(frameKey))
                {
                    continue;
                }

                if (IsLinearTransitionChain(frame, initialNode))
                {
                    continue;
                }

                string reason = frame.GetProperty("expected").GetProperty("reason").GetString() ?? string.Empty;

                if (string.Equals(reason, "budget", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!frame.GetProperty("expected").TryGetProperty("witness", out _))
                {
                    continue;
                }

                yield return new SeedFrameRef(worldId, frameId, null);
            }
        }
    }

    private static IEnumerable<SeedFrameRef> EnumerateLinearCoverageFrames(bool includeBudgetFrames)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(FixturePath));

        foreach (JsonElement world in document.RootElement.GetProperty("worlds").EnumerateArray())
        {
            string worldId = world.GetProperty("id").GetString() ?? string.Empty;
            JsonElement initial = world.GetProperty("initial");
            string initialNode = initial.GetProperty("node").GetString() ?? string.Empty;

            foreach (JsonElement frame in world.GetProperty("frames").EnumerateArray())
            {
                string frameId = frame.GetProperty("id").GetString() ?? string.Empty;
                string frameKey = $"{worldId}|{frameId}";

                if (ExcludedFrameKeys.Contains(frameKey))
                {
                    continue;
                }

                if (!IsLinearTransitionChain(frame, initialNode))
                {
                    continue;
                }

                JsonElement expected = frame.GetProperty("expected");
                string reason = expected.GetProperty("reason").GetString() ?? string.Empty;
                bool isBudget = string.Equals(reason, "budget", StringComparison.Ordinal);

                if (isBudget)
                {
                    if (includeBudgetFrames)
                    {
                        yield return new SeedFrameRef(worldId, frameId, frame.GetProperty("budget").GetInt32());
                    }

                    continue;
                }

                if (!includeBudgetFrames)
                {
                    yield return new SeedFrameRef(worldId, frameId, null);
                }
            }
        }
    }

    private static bool IsLinearTransitionChain(JsonElement frame, string initialNode)
    {
        string node = initialNode;
        Dictionary<(string From, string Principal), int> edgeCounts = [];

        foreach (JsonElement transition in frame.GetProperty("transitions").EnumerateArray())
        {
            string from = transition.GetProperty("from").GetString() ?? string.Empty;
            string principal = transition.GetProperty("principal").GetString() ?? string.Empty;

            if (!string.Equals(from, node, StringComparison.Ordinal))
            {
                return false;
            }

            (string, string) key = (from, principal);
            edgeCounts.TryGetValue(key, out int count);
            count++;

            if (count > 1)
            {
                return false;
            }

            edgeCounts[key] = count;
            node = transition.GetProperty("to").GetString() ?? string.Empty;
        }

        return true;
    }

    private static Fnd156ExpectedFrame LoadExpectedFrame(string worldId, string frameId)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(FixturePath));
        JsonElement frame = document.RootElement.GetProperty("worlds").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == worldId)
            .GetProperty("frames").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == frameId);
        JsonElement expected = frame.GetProperty("expected");

        return new Fnd156ExpectedFrame(
            expected.GetProperty("status").GetString() ?? string.Empty,
            expected.GetProperty("reason").GetString() ?? string.Empty,
            expected.GetProperty("gate").GetString() ?? string.Empty);
    }

    private static (AttackerSecurityStateTraceResponse Trace, Fnd156ExpectedFrame Expected, string Goal) BuildTraceFromSeedFrame(
        string worldId,
        string frameId)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(FixturePath));
        JsonElement world = document.RootElement.GetProperty("worlds").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == worldId);
        JsonElement frame = world.GetProperty("frames").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == frameId);

        JsonElement initial = world.GetProperty("initial");
        string goal = world.GetProperty("goal").GetString() ?? string.Empty;
        string scopeKey = world.GetProperty("scope").GetString() ?? string.Empty;

        AttackerSecurityStateTraceResponse trace = new()
        {
            PathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            SnapshotId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            AuthorizesExecution = false,
            InitialState = new AttackerSecurityStateSnapshot
            {
                NodeId = initial.GetProperty("node").GetString() ?? string.Empty,
                PrincipalId = initial.GetProperty("principal").GetString() ?? string.Empty,
                Tick = initial.GetProperty("tick").GetInt32(),
                PermitUntilTick = initial.GetProperty("permitUntil").GetInt32(),
            },
        };

        if (!frame.GetProperty("coverage").GetBoolean())
        {
            trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
        }

        foreach (JsonElement transition in frame.GetProperty("transitions").EnumerateArray())
        {
            trace.Transitions.Add(MapTransition(transition, scopeKey));
        }

        JsonElement expected = frame.GetProperty("expected");
        Fnd156ExpectedFrame expectedFrame = new(
            expected.GetProperty("status").GetString() ?? string.Empty,
            expected.GetProperty("reason").GetString() ?? string.Empty,
            expected.GetProperty("gate").GetString() ?? string.Empty);

        return (trace, expectedFrame, goal);
    }

    private static (AttackerSecurityStateTraceResponse Trace, Fnd156ExpectedFrame Expected, string Goal)
        BuildBranchingWitnessTraceFromSeedFrame(string worldId, string frameId)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(FixturePath));
        JsonElement world = document.RootElement.GetProperty("worlds").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == worldId);
        JsonElement frame = world.GetProperty("frames").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == frameId);

        string goal = world.GetProperty("goal").GetString() ?? string.Empty;
        string scopeKey = world.GetProperty("scope").GetString() ?? string.Empty;
        JsonElement expected = frame.GetProperty("expected");

        Fnd156ExpectedFrame expectedFrame = new(
            expected.GetProperty("status").GetString() ?? string.Empty,
            expected.GetProperty("reason").GetString() ?? string.Empty,
            expected.GetProperty("gate").GetString() ?? string.Empty);

        List<string> witnessEdgeIds = [];

        foreach (JsonElement witnessStep in expected.GetProperty("witness").EnumerateArray())
        {
            if (witnessStep.TryGetProperty("via", out JsonElement viaElement)
                && viaElement.ValueKind == JsonValueKind.String)
            {
                string? via = viaElement.GetString();

                if (!string.IsNullOrWhiteSpace(via))
                {
                    witnessEdgeIds.Add(via);
                }
            }
        }

        Dictionary<string, AttackerSecurityStateTransition> transitionsById = [];

        foreach (JsonElement transition in frame.GetProperty("transitions").EnumerateArray())
        {
            string id = transition.GetProperty("id").GetString() ?? string.Empty;
            transitionsById[id] = MapTransition(transition, scopeKey);
        }

        JsonElement initial = world.GetProperty("initial");

        AttackerSecurityStateTraceResponse trace = new()
        {
            PathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            SnapshotId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            AuthorizesExecution = false,
            InitialState = new AttackerSecurityStateSnapshot
            {
                NodeId = initial.GetProperty("node").GetString() ?? string.Empty,
                PrincipalId = initial.GetProperty("principal").GetString() ?? string.Empty,
                Tick = initial.GetProperty("tick").GetInt32(),
                PermitUntilTick = initial.GetProperty("permitUntil").GetInt32(),
            },
        };

        if (!frame.GetProperty("coverage").GetBoolean())
        {
            trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
        }

        foreach (string witnessEdgeId in witnessEdgeIds)
        {
            trace.Transitions.Add(transitionsById[witnessEdgeId]);
        }

        foreach (AttackerSecurityStateTransition transition in transitionsById.Values
                     .OrderBy(static transition => transition.TransitionId, StringComparer.Ordinal))
        {
            if (witnessEdgeIds.Contains(transition.TransitionId))
            {
                continue;
            }

            trace.AlternateTransitions.Add(transition);
        }

        return (trace, expectedFrame, goal);
    }

    private static AttackerSecurityStateTransition MapTransition(JsonElement transition, string scopeKey) =>
        new()
        {
            TransitionId = transition.GetProperty("id").GetString() ?? string.Empty,
            FromNodeId = transition.GetProperty("from").GetString() ?? string.Empty,
            ToNodeId = transition.GetProperty("to").GetString() ?? string.Empty,
            PrincipalId = transition.GetProperty("principal").GetString() ?? string.Empty,
            NextPrincipalId = transition.GetProperty("nextPrincipal").GetString() ?? string.Empty,
            ScopeKey = transition.GetProperty("scope").GetString() ?? scopeKey,
            EvidenceKind = MapEvidenceKind(transition.GetProperty("evidence").GetString()),
            ConditionKind = transition.GetProperty("condition").GetString() ?? AttackerSecurityStateConditionKind.Unknown,
            RequiresPermit = transition.GetProperty("needsPermit").GetBoolean(),
            GrantUntilTick = transition.GetProperty("grantUntil").GetInt32(),
            ValidFromTick = transition.GetProperty("begin").GetInt32(),
            ValidToTick = transition.GetProperty("end").GetInt32(),
            IndividualHopConfidence = transition.GetProperty("individualConfidence").GetString() ?? string.Empty,
        };

    private static string MapEvidenceKind(string? raw) =>
        raw switch
        {
            "known" => AttackerSecurityStateEvidenceKind.Known,
            "denied" => AttackerSecurityStateEvidenceKind.Denied,
            _ => AttackerSecurityStateEvidenceKind.Missing,
        };

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArchLucid.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}