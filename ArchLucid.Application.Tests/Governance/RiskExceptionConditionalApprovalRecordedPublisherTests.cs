using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RiskExceptionConditionalApprovalRecordedPublisherTests
{
    [Fact]
    public async Task PublishRecorded_delegates_to_FND137_listener()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();

        Mock<IRiskExceptionConditionalApprovalRecordedListener> listener = new(MockBehavior.Strict);
        listener.Setup(l => l.NotifyRecordedAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        RiskExceptionConditionalApprovalRecordedPublisher sut = new(listener.Object);

        await sut.PublishRecordedAsync(scope, riskExceptionId, "finding-a");

        listener.VerifyAll();
    }
}