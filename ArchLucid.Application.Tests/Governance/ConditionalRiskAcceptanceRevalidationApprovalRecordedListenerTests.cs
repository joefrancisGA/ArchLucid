using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationApprovalRecordedListenerTests
{
    [Fact]
    public async Task NotifyRecorded_refreshes_index_row()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();

        Mock<IConditionalRiskAcceptanceRevalidationIndexMaintainer> maintainer = new(MockBehavior.Strict);
        maintainer.Setup(m => m.RefreshRecordedBasisAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ConditionalRiskAcceptanceRevalidationApprovalRecordedListener sut = new(maintainer.Object);

        await sut.NotifyRecordedAsync(scope, riskExceptionId, "finding-a");

        maintainer.VerifyAll();
    }
}