using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class RunOperatorGovernanceDispositionValidationTests
{
    [Fact]
    public void ValidateApproveAllowed_throws_when_commit_blocking_failures()
    {
        Action act = () =>
            RunOperatorGovernanceDispositionValidation.ValidateApproveAllowed(
                RunOperatorGovernanceDecision.Approved,
                hasCommitBlockingFailures: true);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ValidateApproveAllowed_does_not_throw_when_not_approved_even_with_blocking_failures()
    {
        Action act = () =>
            RunOperatorGovernanceDispositionValidation.ValidateApproveAllowed(
                RunOperatorGovernanceDecision.Rejected,
                hasCommitBlockingFailures: true);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateApproveAllowed_does_not_throw_when_approved_without_blocking_failures()
    {
        Action act = () =>
            RunOperatorGovernanceDispositionValidation.ValidateApproveAllowed(
                RunOperatorGovernanceDecision.Approved,
                hasCommitBlockingFailures: false);

        act.Should().NotThrow();
    }
}
