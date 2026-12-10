using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class EvidenceAcquisitionInvestigationSchedulerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PlanExecutionOrder_prefers_higher_value_per_cost_when_estimates_exist()
    {
        EvidenceAcquisitionInvestigationCandidate cheapHigh = Build(
            "cheap",
            scopeKey: "s1",
            hypothesis: "h1",
            question: "q1",
            ordinal: 5,
            apiCalls: 1,
            workerMs: 100);
        EvidenceAcquisitionInvestigationCandidate expensiveLow = Build(
            "expensive",
            scopeKey: "s1",
            hypothesis: "h2",
            question: "q2",
            ordinal: 9,
            apiCalls: 5,
            workerMs: 500);

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> order =
            EvidenceAcquisitionInvestigationScheduler.PlanExecutionOrder(
                [expensiveLow, cheapHigh],
                "s1",
                Now,
                new InvestigationResourceBudget(10, 1_000));

        order.Should().HaveCount(2);
        order[0].CandidateId.Should().Be("cheap");
    }

    [Fact]
    public void PlanExecutionOrder_excludes_candidates_that_exceed_remaining_budget()
    {
        EvidenceAcquisitionInvestigationCandidate fits = Build("fits", scopeKey: "s1", apiCalls: 2, workerMs: 50);
        EvidenceAcquisitionInvestigationCandidate over = Build("over", scopeKey: "s1", hypothesis: "h2", question: "q2",
            apiCalls: 8, workerMs: 900);

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> order =
            EvidenceAcquisitionInvestigationScheduler.PlanExecutionOrder(
                [fits, over],
                "s1",
                Now,
                new InvestigationResourceBudget(3, 100));

        order.Should().ContainSingle().Which.CandidateId.Should().Be("fits");
    }

    [Fact]
    public void ReplanAfterCompletedProbe_drops_redundant_question_but_keeps_mandatory_reads()
    {
        EvidenceAcquisitionInvestigationCandidate finished = Build(
            "done",
            scopeKey: "s1",
            hypothesis: "shared",
            question: "same-q");
        EvidenceAcquisitionInvestigationCandidate redundant = Build(
            "dup",
            scopeKey: "s1",
            hypothesis: "shared",
            question: "same-q",
            apiCalls: 3,
            workerMs: 30);
        EvidenceAcquisitionInvestigationCandidate mandatory = Build(
            "required",
            scopeKey: "s1",
            hypothesis: "shared",
            question: "same-q",
            mandatory: true,
            apiCalls: 2,
            workerMs: 20);

        HashSet<string> completed = new(StringComparer.Ordinal) { "done" };

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> order =
            EvidenceAcquisitionInvestigationScheduler.ReplanAfterCompletedProbe(
                [finished, redundant, mandatory],
                "s1",
                Now,
                new InvestigationResourceBudget(10, 500),
                "done",
                resolvedAssignedQuestion: true,
                completed);

        order.Should().ContainSingle().Which.CandidateId.Should().Be("required");
    }

    private static EvidenceAcquisitionInvestigationCandidate Build(
        string id,
        string scopeKey = "scope",
        string hypothesis = "hyp",
        string question = "question",
        int ordinal = 1,
        int apiCalls = 1,
        long workerMs = 10,
        bool mandatory = false)
    {
        return new EvidenceAcquisitionInvestigationCandidate
        {
            CandidateId = id,
            HypothesisKey = hypothesis,
            EvidenceQuestion = question,
            ScopeKey = scopeKey,
            MarginalValue = EvidenceAcquisitionMarginalValue.FromOrdinalRank(ordinal),
            EstimatedAzureApiCalls = apiCalls,
            EstimatedWorkerMilliseconds = workerMs,
            MandatoryCriticalInvestigation = mandatory,
        };
    }
}