using ArchLucid.Application.Clarifications;
using ArchLucid.Contracts.Clarifications;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Clarifications;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ReviewClarificationQuestionServiceTests
{
    private static readonly Guid CurrentId = Guid.Parse("10000001-0000-0000-0000-000000000001");
    private static readonly Guid PriorId = Guid.Parse("10000002-0000-0000-0000-000000000002");
    private const string RequestId = "linked-request";
    private const string AssertionId = "aaaaaaaaaaaaaaaa";
    private const string EvidenceId = "bbbbbbbbbbbbbbbb";
    private const string StillOpenId = "cccccccccccccccc";

    private readonly ScopeContext _scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private readonly Mock<IAuthorityQueryService> _authority = new(MockBehavior.Strict);
    private readonly Mock<IArchitectureRequestRepository> _requests = new(MockBehavior.Strict);

    [Fact]
    public async Task UsesPersistedLineageAndAssertionsWithoutCountingTheDisplayCapAsResolution()
    {
        List<Finding> current = Enumerable.Range(0, 7)
            .Select(i => CreateFinding(i.ToString("x16"), FindingSeverity.Critical))
            .Append(CreateFinding(StillOpenId))
            .ToList();
        ConfigureCurrentRead(current);
        ConfigureRequest(PriorId.ToString("D"));
        _authority.Setup(q => q.GetRunDetailAsync(_scope, PriorId, CancellationToken.None))
            .ReturnsAsync(Detail(PriorId, [CreateFinding(AssertionId), CreateFinding(EvidenceId), CreateFinding(StillOpenId)]));

        ReviewClarificationQuestionsResponse response =
            await CreateService().GetQuestionsAsync(_scope, CurrentId, null, CancellationToken.None);

        response.Questions.Should().HaveCount(7);
        response.Questions.Should().NotContain(question => question.QuestionId == StillOpenId);
        response.DeltaFromPriorRun.Should().NotBeNull();
        ReviewClarificationDelta delta = response.DeltaFromPriorRun!;
        delta.PriorRunId.Should().Be(PriorId.ToString("N"));
        delta.ResolvedByAssertionQuestionIds.Should().Equal(AssertionId);
        delta.ResolvedByEvidenceQuestionIds.Should().Equal(EvidenceId);
        delta.StillOpenQuestionIds.Should().Equal(StillOpenId);
    }

    [Fact]
    public async Task MissingInScopePriorDoesNotProduceZeroCounts()
    {
        ConfigureCurrentRead([]);
        ConfigureRequest(PriorId.ToString("D"));
        _authority.Setup(q => q.GetRunDetailAsync(_scope, PriorId, CancellationToken.None))
            .ReturnsAsync((RunDetailDto?)null);

        ReviewClarificationQuestionsResponse response =
            await CreateService().GetQuestionsAsync(_scope, CurrentId, null, CancellationToken.None);

        response.DeltaFromPriorRun.Should().BeNull();
    }

    [Fact]
    public async Task MissingCurrentFindingsDoNotTriggerLineageLookup()
    {
        _authority.Setup(q => q.GetRunDetailAsync(_scope, CurrentId, CancellationToken.None))
            .ReturnsAsync(new RunDetailDto { Run = new RunRecord { ArchitectureRequestId = RequestId, RunId = CurrentId } });

        ReviewClarificationQuestionsResponse response =
            await CreateService().GetQuestionsAsync(_scope, CurrentId, null, CancellationToken.None);

        response.DeltaFromPriorRun.Should().BeNull();
        _requests.VerifyNoOtherCalls();
    }

    private void ConfigureCurrentRead(List<Finding> findings) =>
        _authority.Setup(q => q.GetRunDetailAsync(_scope, CurrentId, CancellationToken.None))
            .ReturnsAsync(Detail(CurrentId, findings));

    private void ConfigureRequest(string priorRunId) =>
        _requests.Setup(r => r.GetByIdAsync(RequestId, CancellationToken.None))
            .ReturnsAsync(new ArchitectureRequest
            {
                RequestId = RequestId,
                PriorRunId = priorRunId,
                Assumptions = [$"[finding-clarification] Operator confirmed the control. [q={AssertionId}]"],
            });

    private ReviewClarificationQuestionService CreateService() =>
        new(_authority.Object, new ReviewClarificationQuestionDeriver([new FixtureRule()]), new(), _requests.Object);

    private static RunDetailDto Detail(Guid runId, List<Finding> findings) => new()
    {
        Run = new RunRecord { ArchitectureRequestId = RequestId, RunId = runId },
        FindingsSnapshot = new FindingsSnapshot { RunId = runId, Findings = findings },
    };

    private static Finding CreateFinding(string id, FindingSeverity severity = FindingSeverity.Warning) =>
        new() { FindingId = id, FindingType = "fixture", Severity = severity };

    private sealed class FixtureRule : IReviewClarificationRule
    {
        public string SupportedFindingType => "fixture";

        public IEnumerable<ReviewClarificationQuestion> Derive(Finding finding)
        {
            yield return new ReviewClarificationQuestion { QuestionId = finding.FindingId, Severity = finding.Severity };
        }
    }
}
