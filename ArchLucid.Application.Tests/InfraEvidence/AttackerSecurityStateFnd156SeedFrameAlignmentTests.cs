using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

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

    [Theory]
    [InlineData("incompatible-identity", "all-hops-individually-confirmed")]
    [InlineData("verified-handoff", "known-handoff")]
    [InlineData("conditional-or-denied", "unchecked-condition")]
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

    private readonly record struct Fnd156ExpectedFrame(string Status, string Reason, string Gate);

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

    private static AttackerSecurityStateTransition MapTransition(JsonElement transition, string scopeKey) =>
        new()
        {
            TransitionId = transition.GetProperty("id").GetString() ?? string.Empty,
            FromNodeId = transition.GetProperty("from").GetString() ?? string.Empty,
            ToNodeId = transition.GetProperty("to").GetString() ?? string.Empty,
            PrincipalId = transition.GetProperty("principal").GetString() ?? string.Empty,
            NextPrincipalId = transition.GetProperty("nextPrincipal").GetString() ?? string.Empty,
            ScopeKey = scopeKey,
            EvidenceKind = MapEvidenceKind(transition.GetProperty("evidence").GetString()),
            ConditionKind = transition.GetProperty("condition").GetString() ?? AttackerSecurityStateConditionKind.Unknown,
            RequiresPermit = transition.GetProperty("needsPermit").GetBoolean(),
            GrantUntilTick = transition.GetProperty("grantUntil").GetInt32(),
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