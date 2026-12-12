using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailPageBundleAuthorizedReadTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public void Ready_exposes_the_loaded_detail()
    {
        RunDetailDto detail = new()
        {
            Run = new RunRecord { RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd") },
        };

        RunDetailPageBundleAuthorizedRead authorized = RunDetailPageBundleAuthorizedRead.Ready(Scope, detail);

        authorized.Terminal.Should().BeNull();
        authorized.RequireDetail().Should().BeSameAs(detail);
        authorized.Scope.Should().BeSameAs(Scope);
    }

    [Fact]
    public void Stopped_has_no_detail_to_require()
    {
        IActionResult terminal = new NotFoundResult();
        RunDetailPageBundleAuthorizedRead authorized = RunDetailPageBundleAuthorizedRead.Stopped(Scope, terminal);

        authorized.Terminal.Should().BeSameAs(terminal);
        authorized.Detail.Should().BeNull();
        Action require = () => authorized.RequireDetail();
        require.Should().Throw<InvalidOperationException>();
    }
}
