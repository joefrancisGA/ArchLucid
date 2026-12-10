using System.Security.Claims;

using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Api.Controllers.Pilots;
using ArchLucid.Api.Support;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Pilots;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;
using ArchLucid.TestSupport.SealedManifest;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

/// <summary>
/// FND-207: a pinned sponsor-report download must consult the live architecture share
/// before the committed manifest or report body is loaded.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SponsorReportShareAccessTests
{
    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Fact]
    public async Task Revoked_share_stops_sponsor_review_packet_before_the_pinned_manifest()
    {
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IPilotsApplicationService> pilots = new(MockBehavior.Strict);
        NotFoundResult denial = new();
        PilotsController controller = CreatePilotsController(authority.Object, pilots.Object, denial);

        IActionResult result = await controller.GetExecutiveReviewPacket(RunId.ToString("D"), CancellationToken.None);

        result.Should().BeSameAs(denial);
        authority.VerifyNoOtherCalls();
        pilots.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Revoked_share_stops_sponsor_one_pager_before_pdf_generation()
    {
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IPilotsApplicationService> pilots = new(MockBehavior.Strict);
        NotFoundResult denial = new();
        PilotsController controller = CreatePilotsController(authority.Object, pilots.Object, denial);

        IActionResult result = await controller.PostSponsorOnePager(RunId.ToString("D"), CancellationToken.None);

        result.Should().BeSameAs(denial);
        authority.VerifyNoOtherCalls();
        pilots.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Current_share_still_returns_the_pinned_sponsor_review_packet()
    {
        Mock<IPilotsApplicationService> pilots = new();
        pilots
            .Setup(service => service.TryBuildExecutiveReviewPacketMarkdownAsync(RunId.ToString("D"), CancellationToken.None))
            .ReturnsAsync("# sponsor packet");

        PilotsController controller = CreatePilotsController(
            SealedManifestHashTestSupport.CreateAuthorityQueryServiceForAnyRun(),
            pilots.Object,
            denial: null);

        IActionResult result = await controller.GetExecutiveReviewPacket(RunId.ToString("D"), CancellationToken.None);

        ContentResult content = result.Should().BeOfType<ContentResult>().Subject;
        content.Content.Should().Be("# sponsor packet");
    }

    [Fact]
    public async Task Revoked_share_stops_sponsor_summary_export_before_markdown_generation()
    {
        Mock<IRunSummaryOnePagerExportService> exportService = new(MockBehavior.Strict);
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        NotFoundResult denial = new();
        ArchitectureExportController controller = CreateExportController(exportService.Object, authority.Object, denial);

        IActionResult result = await controller.ExportRunSummary(RunId.ToString("N"), CancellationToken.None);

        result.Should().BeSameAs(denial);
        exportService.VerifyNoOtherCalls();
        authority.VerifyNoOtherCalls();
    }

    private static PilotsController CreatePilotsController(
        IAuthorityQueryService authority,
        IPilotsApplicationService pilots,
        IActionResult? denial)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(Scope);

        Mock<IArchitectureShareAccessGate> gate = new(MockBehavior.Strict);
        gate
            .Setup(service => service.EnsureRunReadAllowedAsync(
                It.IsAny<ControllerBase>(),
                It.IsAny<ClaimsPrincipal>(),
                Scope,
                RunId,
                CancellationToken.None))
            .ReturnsAsync(denial);

        return new PilotsController(
            pilots,
            scope.Object,
            authority,
            Mock.Of<IRunDetailQueryService>(),
            SealedManifestHashTestSupport.CreateManifestHashService(),
            gate.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }

    private static ArchitectureExportController CreateExportController(
        IRunSummaryOnePagerExportService exportService,
        IAuthorityQueryService authority,
        IActionResult? denial)
    {
        Mock<IOptionsMonitor<GenerateRunSummaryOptions>> options = new();
        options.Setup(monitor => monitor.CurrentValue).Returns(new GenerateRunSummaryOptions { Enabled = true });

        Mock<IScopeContextProvider> scope = new();
        scope.Setup(provider => provider.GetCurrentScope()).Returns(Scope);

        Mock<IArchitectureShareAccessGate> gate = new(MockBehavior.Strict);
        gate
            .Setup(service => service.EnsureRunReadAllowedAsync(
                It.IsAny<ControllerBase>(),
                It.IsAny<ClaimsPrincipal>(),
                Scope,
                RunId,
                CancellationToken.None))
            .ReturnsAsync(denial);

        return new ArchitectureExportController(
            exportService,
            options.Object,
            scope.Object,
            authority,
            SealedManifestHashTestSupport.CreateManifestHashService(),
            gate.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }
}
