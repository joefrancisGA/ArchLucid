using System.Text.Json;

using ArchLucid.Application.Tests.InfraEvidence.SyntheticAzureWorlds;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Application.Tests.Analysis;

/// <summary>
/// FND-116 JSON oracle harness: independently authored cases pin the shared authority conflict gate
/// across SecureNow synthetic worlds, Architecture finding-merge channels, and storage resource coverage.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116CrossProductConflictGateHarnessTests
{
    private static readonly DateTime HistoricalAsOf = new(2026, 11, 27, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Pinned_conflict_gate_oracle_matches_Evaluate_and_hold_predicates()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");
            FindingsSnapshot snapshot = BuildSnapshot(caseRow.GetProperty("fixture"));

            bool expectedUnresolved = expect.GetProperty("hasUnresolvedEvidenceConflict").GetBoolean();
            bool expectedCanAssertAbsence = expect.GetProperty("canAssertAbsence").GetBoolean();
            bool expectedIncludesReason = expect.GetProperty("includesEvidenceConflictReason").GetBoolean();
            string expectedState = expect.GetProperty("evaluateState").GetString()!;

            Assert.Equal(expectedUnresolved, AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot));
            AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(snapshot);
            Assert.Equal(expectedCanAssertAbsence, coverage.CanAssertAbsence);
            Assert.Equal(expectedState, coverage.State);
            Assert.Equal(
                expectedIncludesReason,
                coverage.ReasonCodes.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode));

            if (expect.TryGetProperty("hasCommitBlockingFailures", out JsonElement commitBlockedExpect))
            {
                Assert.Equal(commitBlockedExpect.GetBoolean(), AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
            }

            if (expect.TryGetProperty("evaluateFreshness", out JsonElement freshnessExpect))
            {
                Assert.Equal(freshnessExpect.GetString(), coverage.Freshness);
            }

            Assert.True(
                expectedUnresolved || !expectedIncludesReason,
                $"Case '{id}' cannot clear the merge channel while still advertising {AuthorityAnalysisCoverage.EvidenceConflictReasonCode}.");
        }
    }

    private static FindingsSnapshot BuildSnapshot(JsonElement fixture) =>
        fixture.GetProperty("kind").GetString() switch
        {
            "secureNowSynthetic" => BuildSecureNowSyntheticConflictSnapshot(
                fixture.GetProperty("firstRationale").GetString()!,
                fixture.GetProperty("secondRationale").GetString()!),
            "architectureFindingMergeConflict" => BuildArchitectureFindingMergeConflictSnapshot(),
            "resolvedAcceptPrimaryMerge" => BuildResolvedAcceptPrimaryMergeSnapshot(),
            "storageResourceCoverageConflict" => BuildStorageResourceCoverageConflictSnapshot(),
            "sealedHistoricalReplayConflict" => BuildSealedHistoricalReplayConflictSnapshot(),
            "commitBlockingEngineFailureConflict" => BuildCommitBlockingEngineFailureConflictSnapshot(),
            "historicalSnapshotRoundTrip" => BuildHistoricalSnapshotRoundTripSnapshot(),
            var kind => throw new InvalidOperationException($"Unknown FND-116 fixture kind '{kind}'."),
        };

    private static FindingsSnapshot BuildHistoricalSnapshotRoundTripSnapshot()
    {
        FindingsSnapshot original = BuildArchitectureFindingMergeConflictSnapshot();
        original.CreatedUtc = HistoricalAsOf;

        string json = JsonSerializer.Serialize(original);
        FindingsSnapshot restored = JsonSerializer.Deserialize<FindingsSnapshot>(json)!;

        return restored;
    }

    private static FindingsSnapshot BuildSecureNowSyntheticConflictSnapshot(
        string firstRationale, string secondRationale)
    {
        var world = SyntheticAzureWorldCatalog.PublicExposureVsPrivateEndpoint();
        var paths = world.Materialize(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (path, hops) = paths.Single(x => x.Path.PathId == SyntheticAzureWorldCatalog.PublicPathId);
        string reference = hops[0].EvidenceReference
            ?? throw new InvalidOperationException("Fixture evidence is missing.");
        var snapshot = new FindingsSnapshot { GenerationStatus = FindingsSnapshotGenerationStatus.Complete };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
            snapshot,
            [
                Report("observed", "a-source", firstRationale, FindingSeverity.Info, path.PathId, reference),
                Report(
                    "independent",
                    "b-source",
                    secondRationale,
                    FindingSeverity.Critical,
                    path.PathId,
                    reference),
            ],
            TimeProvider.System);

        return snapshot;
    }

    private static FindingsSnapshot BuildArchitectureFindingMergeConflictSnapshot() =>
        new()
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "arch-merge-conflict",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };

    private static FindingsSnapshot BuildResolvedAcceptPrimaryMergeSnapshot() =>
        new()
        {
            CreatedUtc = HistoricalAsOf,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "resolved-merge",
                    FindingType = AuthorityAnalysisCoverage.ResolvedMergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    Properties =
                    {
                        [AuthorityAnalysisCoverage.MergeConflictResolutionActionProperty] =
                            nameof(FindingMergeConflictResolutionAction.AcceptPrimary),
                    },
                },
            ],
        };

    private static FindingsSnapshot BuildCommitBlockingEngineFailureConflictSnapshot() =>
        new()
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "arch-merge-conflict",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
            EngineFailures =
            [
                new FindingEngineFailure
                {
                    EngineType = "finding-merge-conflict",
                    Category = "Cost",
                    ExceptionType = "FindingMergeConflict",
                    ErrorMessage = "Competing cost evidence.",
                },
            ],
        };

    private static FindingsSnapshot BuildSealedHistoricalReplayConflictSnapshot() =>
        new()
        {
            CreatedUtc = HistoricalAsOf,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "arch-merge-conflict",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };

    private static FindingsSnapshot BuildStorageResourceCoverageConflictSnapshot() =>
        new()
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            ResourceCoverage = new ResourceAnalysisCoverageDetail(
                1,
                AnalysisCoverageStates.Incomplete,
                Guid.NewGuid(),
                new Dictionary<string, int>(),
                0,
                [
                    new(
                        "/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/a",
                        "a",
                        "Microsoft.Storage/storageAccounts",
                        "AllowBlobPublicAccess",
                        "partial",
                        AuthorityAnalysisCoverage.EvidenceConflictReasonCode,
                        null,
                        null,
                        null),
                ]),
        };

    private static Finding Report(
        string id,
        string engine,
        string rationale,
        FindingSeverity severity,
        Guid pathId,
        string reference) =>
        new()
        {
            FindingId = id,
            FindingType = "SyntheticPathObservation",
            Category = "Network",
            EngineType = engine,
            PolicyRuleId = "synthetic-network-observation",
            Title = "Scoped synthetic path observation",
            Rationale = rationale,
            Severity = severity,
            RelatedNodeIds = [pathId.ToString("D")],
            EvidenceRefs = [reference],
        };

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd116", "conflict-gate-cases.json");
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException("FND-116 conflict gate oracle fixture is absent.");
    }
}