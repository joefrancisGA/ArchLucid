using System.Data;
using System.Text.Json;

using ArchLucid.Application.Scim;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Scim;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ScimGroupServiceSameTxAuditTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid GroupId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task PatchMembersAsync_WhenSqlUnitOfWorkAvailable_CoCommitsMembersAndRequiredAudit()
    {
        (ScimGroupService sut, Mock<IScimGroupRepository> groups, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> sequence) =
            CreateSqlSut();

        groups
            .Setup(repository => repository.SetMembersAsync(
                TenantId,
                GroupId,
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => sequence.Add("members"))
            .Returns(Task.CompletedTask);

        JsonElement patch = JsonDocument.Parse(
            """{"Operations":[{"op":"add","path":"members","value":[{"value":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"}]}]}""").RootElement;

        await sut.PatchMembersAsync(TenantId, GroupId, patch, CancellationToken.None);

        sequence.Should().Equal("members", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PatchMembersAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (ScimGroupService sut, Mock<IScimGroupRepository> groups, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        groups
            .Setup(repository => repository.SetMembersAsync(
                TenantId,
                GroupId,
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        JsonElement patch = JsonDocument.Parse(
            """{"Operations":[{"op":"add","path":"members","value":[{"value":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"}]}]}""").RootElement;

        Func<Task> act = () => sut.PatchMembersAsync(TenantId, GroupId, patch, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReplaceAsync_WhenSqlUnitOfWorkAvailable_CoCommitsReplaceAndRequiredAudit()
    {
        (ScimGroupService sut, Mock<IScimGroupRepository> groups, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> sequence) =
            CreateSqlSut();

        groups
            .Setup(repository => repository.ReplaceAsync(
                TenantId,
                GroupId,
                "g-ext",
                "Engineers",
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => sequence.Add("replace"))
            .Returns(Task.CompletedTask);

        JsonElement resource = JsonDocument.Parse(
            """{"displayName":"Engineers","externalId":"g-ext"}""").RootElement;

        await sut.ReplaceAsync(TenantId, GroupId, resource, CancellationToken.None);

        sequence.Should().Equal("replace", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReplaceAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (ScimGroupService sut, Mock<IScimGroupRepository> groups, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        groups
            .Setup(repository => repository.ReplaceAsync(
                TenantId,
                GroupId,
                "g-ext",
                "Engineers",
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        JsonElement resource = JsonDocument.Parse(
            """{"displayName":"Engineers","externalId":"g-ext"}""").RootElement;

        Func<Task> act = () => sut.ReplaceAsync(TenantId, GroupId, resource, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (
        ScimGroupService Sut,
        Mock<IScimGroupRepository> Groups,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Sequence) CreateSqlSut(bool failAudit = false)
    {
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        List<string> sequence = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IScimGroupRepository> groups = new();
        groups
            .Setup(repository => repository.GetByIdAsync(TenantId, GroupId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScimGroupRecord
            {
                Id = GroupId,
                TenantId = TenantId,
                ExternalId = "g",
                DisplayName = "G",
            });
        groups
            .Setup(repository => repository.ListMemberUserIdsAsync(TenantId, GroupId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        Mock<IAuditService> audit = new();

        if (failAudit)
        {
            audit
                .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit store unavailable"));
        }
        else
        {
            audit
                .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .Callback(() => sequence.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        ScimGroupService sut = new(groups.Object, audit.Object, factory.Object, NullLogger<ScimGroupService>.Instance);

        return (sut, groups, unitOfWork, sequence);
    }
}
