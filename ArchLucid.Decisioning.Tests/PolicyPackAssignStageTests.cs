using System.Text.Json;

using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks.Stages;
using ArchLucid.Persistence.Governance;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class PolicyPackAssignStageTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PackId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task AssignAsync_returns_existing_assignment_when_identical_pack_version_scope_retry()
    {
        InMemoryPolicyPackAssignmentRepository repository = new();
        Mock<IPolicyPackResolverCacheInvalidator> invalidator = new();
        invalidator
            .Setup(i => i.InvalidateTenantAsync(TenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IPolicyPackChangeLogAppender> changeLog = new();
        changeLog
            .Setup(c => c.AppendAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        PolicyPackAssignStage sut = new(repository, invalidator.Object, changeLog.Object);

        PolicyPackAssignment first = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: true,
            CancellationToken.None);

        PolicyPackAssignment second = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: true,
            CancellationToken.None);

        second.AssignmentId.Should().Be(first.AssignmentId);

        IReadOnlyList<PolicyPackAssignment> rows =
            await repository.ListByScopeAsync(TenantId, WorkspaceId, ProjectId, CancellationToken.None);

        rows.Should().ContainSingle();
        changeLog.Verify(
            c => c.AppendAsync(
                PackId,
                TenantId,
                WorkspaceId,
                ProjectId,
                PolicyPackChangeTypes.Assigned,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AssignAsync_returns_existing_assignment_when_version_differs_only_by_casing()
    {
        InMemoryPolicyPackAssignmentRepository repository = new();
        Mock<IPolicyPackResolverCacheInvalidator> invalidator = new();
        invalidator
            .Setup(i => i.InvalidateTenantAsync(TenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IPolicyPackChangeLogAppender> changeLog = new();
        changeLog
            .Setup(c => c.AppendAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        PolicyPackAssignStage sut = new(repository, invalidator.Object, changeLog.Object);

        PolicyPackAssignment first = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "v1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: true,
            CancellationToken.None);

        PolicyPackAssignment second = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "V1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: true,
            CancellationToken.None);

        second.AssignmentId.Should().Be(first.AssignmentId);

        IReadOnlyList<PolicyPackAssignment> rows =
            await repository.ListByScopeAsync(TenantId, WorkspaceId, ProjectId, CancellationToken.None);

        rows.Should().ContainSingle();
        changeLog.Verify(
            c => c.AppendAsync(
                PackId,
                TenantId,
                WorkspaceId,
                ProjectId,
                PolicyPackChangeTypes.Assigned,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AssignAsync_records_initial_enabled_state_in_change_log(bool isEnabled)
    {
        InMemoryPolicyPackAssignmentRepository assignments = new();
        InMemoryPolicyPackChangeLogRepository audit = new();
        PolicyPackChangeLogAppender appender = new(audit, NullLogger<PolicyPackChangeLogAppender>.Instance);
        Mock<IPolicyPackResolverCacheInvalidator> invalidator = new();
        invalidator
            .Setup(i => i.InvalidateTenantAsync(TenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        PolicyPackAssignStage sut = new(assignments, invalidator.Object, appender);

        PolicyPackAssignment assignment = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: isEnabled,
            CancellationToken.None);

        IReadOnlyList<PolicyPackChangeLogEntry> entries =
            await audit.GetByPolicyPackIdAsync(PackId, cancellationToken: CancellationToken.None);
        PolicyPackChangeLogEntry entry = entries.Should().ContainSingle().Which;
        entry.ChangeType.Should().Be(PolicyPackChangeTypes.Assigned);
        using JsonDocument snapshot = JsonDocument.Parse(entry.NewValue!);
        snapshot.RootElement.TryGetProperty("isEnabled", out JsonElement enabled).Should().BeTrue();
        enabled.GetBoolean().Should().Be(assignment.IsEnabled).And.Be(isEnabled);
    }

    [Fact]
    public async Task TryArchiveAssignmentAsync_returns_true_when_assignment_already_archived()
    {
        InMemoryPolicyPackAssignmentRepository repository = new();
        Mock<IPolicyPackResolverCacheInvalidator> invalidator = new();
        invalidator
            .Setup(i => i.InvalidateTenantAsync(TenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IPolicyPackChangeLogAppender> changeLog = new();
        changeLog
            .Setup(c => c.AppendAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        PolicyPackAssignStage sut = new(repository, invalidator.Object, changeLog.Object);

        PolicyPackAssignment assignment = await sut.AssignAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            PackId,
            "1.0.0",
            GovernanceScopeLevel.Project,
            isPinned: true,
            isOrganizationRequired: false,
            isEnabled: true,
            CancellationToken.None);

        bool first = await sut.TryArchiveAssignmentAsync(TenantId, assignment.AssignmentId, CancellationToken.None);
        bool second = await sut.TryArchiveAssignmentAsync(TenantId, assignment.AssignmentId, CancellationToken.None);

        first.Should().BeTrue();
        second.Should().BeTrue();
        changeLog.Verify(
            c => c.AppendAsync(
                PackId,
                TenantId,
                WorkspaceId,
                ProjectId,
                PolicyPackChangeTypes.AssignmentArchived,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
