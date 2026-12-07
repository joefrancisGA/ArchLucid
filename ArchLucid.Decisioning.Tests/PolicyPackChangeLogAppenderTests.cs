using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks.Stages;

using FluentAssertions;

using Moq;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class PolicyPackChangeLogAppenderTests
{
    private static readonly Guid PackId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task AppendAsync_propagates_repository_failure()
    {
        InvalidOperationException expected = new("changelog store unavailable");
        Mock<IPolicyPackChangeLogRepository> repository = new();
        repository
            .Setup(r => r.AppendAsync(
                It.IsAny<PolicyPackChangeLogEntry>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<System.Data.IDbConnection?>(),
                It.IsAny<System.Data.IDbTransaction?>()))
            .ThrowsAsync(expected);

        PolicyPackChangeLogAppender sut = new(repository.Object);

        Func<Task> act = () => sut.AppendAsync(
            PackId,
            TenantId,
            WorkspaceId,
            ProjectId,
            PolicyPackChangeTypes.Assigned,
            "operator@test",
            previousValue: null,
            newValue: "{}",
            summaryText: "assigned",
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("changelog store unavailable");
    }
}