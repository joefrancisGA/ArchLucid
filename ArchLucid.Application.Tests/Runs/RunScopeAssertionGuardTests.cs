using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RunScopeAssertionGuardTests
{
    private static readonly Guid Tenant = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Workspace = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Project = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public void EnsureCallerScopeMatchesRunOrThrow_matching_scope_does_not_throw()
    {
        ScopeContext caller = CreateScope(Tenant, Workspace, Project);
        RunRecord run = CreateRun(Tenant, Workspace, Project);

        Action act = () => RunScopeAssertionGuard.EnsureCallerScopeMatchesRunOrThrow(
            caller,
            run,
            run.RunId.ToString("D"),
            "finalize");

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureCallerScopeMatchesRunOrThrow_mismatched_tenant_throws_ConflictException()
    {
        ScopeContext caller = CreateScope(Guid.NewGuid(), Workspace, Project);
        RunRecord run = CreateRun(Tenant, Workspace, Project);

        Action act = () => RunScopeAssertionGuard.EnsureCallerScopeMatchesRunOrThrow(
            caller,
            run,
            "run-label",
            "finalize");

        act.Should().Throw<ConflictException>()
            .WithMessage("*finalize*run-label*");
    }

    [Fact]
    public void EnsureCallerScopeMatchesRunOrThrow_mismatched_workspace_throws_ConflictException()
    {
        ScopeContext caller = CreateScope(Tenant, Guid.NewGuid(), Project);
        RunRecord run = CreateRun(Tenant, Workspace, Project);

        Action act = () => RunScopeAssertionGuard.EnsureCallerScopeMatchesRunOrThrow(
            caller,
            run,
            "run-label",
            "commit");

        act.Should().Throw<ConflictException>()
            .WithMessage("*commit*");
    }

    [Fact]
    public void EnsureCallerScopeMatchesRunOrThrow_mismatched_project_throws_ConflictException()
    {
        ScopeContext caller = CreateScope(Tenant, Workspace, Guid.NewGuid());
        RunRecord run = CreateRun(Tenant, Workspace, Project);

        Action act = () => RunScopeAssertionGuard.EnsureCallerScopeMatchesRunOrThrow(
            caller,
            run,
            "run-label",
            "replay");

        act.Should().Throw<ConflictException>()
            .WithMessage("*replay*");
    }

    [Fact]
    public void EnsureCallerScopeMatchesRunOrThrow_null_caller_scope_throws()
    {
        RunRecord run = CreateRun(Tenant, Workspace, Project);

        Action act = () => RunScopeAssertionGuard.EnsureCallerScopeMatchesRunOrThrow(
            null!,
            run,
            "run-label",
            "finalize");

        act.Should().Throw<ArgumentNullException>().WithParameterName("callerScope");
    }

    private static ScopeContext CreateScope(Guid tenantId, Guid workspaceId, Guid projectId) =>
        new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
        };

    private static RunRecord CreateRun(Guid tenantId, Guid workspaceId, Guid projectId) =>
        new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ScopeProjectId = projectId,
            RunId = Guid.NewGuid(),
            ProjectId = "slug",
            CreatedUtc = DateTime.UtcNow,
        };
}
