using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class EvidenceAcquisitionCandidatePlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SelectForScope_prefers_calibrated_marginal_value_over_ordinal()
    {
        EvidenceAcquisitionInvestigationCandidate high = Build(
            "a",
            scopeKey: "scope-a",
            hypothesis: "h-cal",
            question: "q-cal",
            ordinal: 1,
            calibrated: 0.8m);
        EvidenceAcquisitionInvestigationCandidate low = Build(
            "b",
            scopeKey: "scope-a",
            hypothesis: "h-ord",
            question: "q-ord",
            ordinal: 99,
            calibrated: null);

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> ordered =
            EvidenceAcquisitionCandidatePlanner.SelectForScope([low, high], "scope-a", Now);

        ordered.Should().HaveCount(2);
        ordered[0].CandidateId.Should().Be("a");
        ordered[1].CandidateId.Should().Be("b");
    }

    [Fact]
    public void SelectForScope_drops_stale_and_out_of_scope_candidates()
    {
        EvidenceAcquisitionInvestigationCandidate fresh = Build("fresh", scopeKey: "tenant-1");
        EvidenceAcquisitionInvestigationCandidate stale = Build(
            "stale",
            scopeKey: "tenant-1",
            staleAfter: Now.AddMinutes(-1));
        EvidenceAcquisitionInvestigationCandidate foreign = Build("foreign", scopeKey: "tenant-2");

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> ordered =
            EvidenceAcquisitionCandidatePlanner.SelectForScope([fresh, stale, foreign], "tenant-1", Now);

        ordered.Should().ContainSingle().Which.CandidateId.Should().Be("fresh");
    }

    [Fact]
    public void SelectForScope_drops_redundant_identical_hypothesis_and_question()
    {
        EvidenceAcquisitionInvestigationCandidate first = Build("first", hypothesis: "h1", question: "q1", ordinal: 5);
        EvidenceAcquisitionInvestigationCandidate duplicate = Build("dup", hypothesis: "h1", question: "q1", ordinal: 99);

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> ordered =
            EvidenceAcquisitionCandidatePlanner.SelectForScope([first, duplicate], "scope", Now);

        ordered.Should().ContainSingle().Which.CandidateId.Should().Be("first");
    }

    [Fact]
    public void SelectForScope_requires_completed_prerequisite_probes()
    {
        EvidenceAcquisitionInvestigationCandidate blocked = Build(
            "blocked",
            hypothesis: "blocked-hyp",
            question: "blocked-q",
            prerequisites: ["probe-root"]);
        EvidenceAcquisitionInvestigationCandidate ready = Build(
            "ready",
            hypothesis: "ready-hyp",
            question: "ready-q");

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> withoutRoot =
            EvidenceAcquisitionCandidatePlanner.SelectForScope([blocked, ready], "scope", Now);

        withoutRoot.Should().ContainSingle().Which.CandidateId.Should().Be("ready");

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> withRoot =
            EvidenceAcquisitionCandidatePlanner.SelectForScope(
                [blocked, ready],
                "scope",
                Now,
                completedProbeIds: new HashSet<string>(["probe-root"], StringComparer.Ordinal));

        withRoot.Select(c => c.CandidateId).Should().BeEquivalentTo(["blocked", "ready"]);
    }

    [Fact]
    public void FromInformationGain_maps_tb2414_fields_without_inventing_calibrated_value()
    {
        InformationGainInvestigationCandidate source = new()
        {
            HypothesisKey = "exposure",
            EvidenceQuestion = "Is port 443 reachable?",
            OpenAssertionCount = 2,
            MarginalUnresolvedHighSeverityCount = 1,
        };

        EvidenceAcquisitionInvestigationCandidate mapped = EvidenceAcquisitionCandidatePlanner.FromInformationGain(
            source,
            candidateId: "c-1",
            scopeKey: "project",
            EvidenceAcquisitionMarginalValue.FromOrdinalRank(3),
            evidenceProvenance: "finding-verification:fixture");

        mapped.HypothesisKey.Should().Be("exposure");
        mapped.MarginalValue.Kind.Should().Be(EvidenceAcquisitionValueKind.Ordinal);
        mapped.MarginalValue.CalibratedDecisionLossReduction.Should().BeNull();
        mapped.CostEstimateUnavailable.Should().BeFalse();
    }

    private static EvidenceAcquisitionInvestigationCandidate Build(
        string id,
        string scopeKey = "scope",
        string hypothesis = "hyp",
        string question = "question",
        int ordinal = 1,
        decimal? calibrated = null,
        DateTimeOffset? staleAfter = null,
        IReadOnlyList<string>? prerequisites = null)
    {
        EvidenceAcquisitionMarginalValue marginal = calibrated is decimal loss
            ? EvidenceAcquisitionMarginalValue.FromCalibratedLoss(loss)
            : EvidenceAcquisitionMarginalValue.FromOrdinalRank(ordinal);

        return new EvidenceAcquisitionInvestigationCandidate
        {
            CandidateId = id,
            HypothesisKey = hypothesis,
            EvidenceQuestion = question,
            ScopeKey = scopeKey,
            MarginalValue = marginal,
            StaleAfterUtc = staleAfter,
            PrerequisiteProbeIds = prerequisites ?? [],
        };
    }
}