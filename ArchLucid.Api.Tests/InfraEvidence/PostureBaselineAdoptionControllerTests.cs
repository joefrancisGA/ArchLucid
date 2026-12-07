using System.Security.Claims;

using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PostureBaselineAdoptionControllerTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
    };
    private const string Projection = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string Header = "SecureNow-Posture-Projection";

    [Fact]
    public async Task Explicit_adoption_uses_authenticated_subject_and_exact_project_snapshot_and_projection()
    {
        Guid snapshot = Guid.NewGuid();
        Guid designation = Guid.NewGuid();
        var adoption = new Mock<IPostureBaselineAdoption>(MockBehavior.Strict);
        using var cancellation = new CancellationTokenSource();
        adoption.Setup(service => service.AdoptAsync(ProjectScopeKey.From(Scope), snapshot, Projection,
                "authenticated-user", "accepted", cancellation.Token))
            .ReturnsAsync(designation);
        var controller = Controller(adoption.Object);
        controller.Request.Headers[Header] = Projection.ToLowerInvariant();

        var response = Assert.IsType<OkObjectResult>(await controller.DesignateBaseline(new()
        {
            SnapshotId = snapshot, BaselineKind = AzureInventoryBaselineKind.Security,
            DesignatedBy = "untrusted-body", Notes = "accepted",
        }, cancellation.Token));
        var body = Assert.IsType<AzureInventoryBaselineDesignateResult>(response.Value);
        Assert.True(body.Succeeded);
        Assert.Equal(designation, body.BaselineId);
        adoption.VerifyAll();
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("ambiguous")]
    [InlineData("non-security")]
    [InlineData("missing-actor")]
    [InlineData("oversized-notes")]
    [InlineData("storage-not-available")]
    public async Task Rejected_opt_in_never_falls_back_to_a_metadata_write(string variation)
    {
        var adoption = new Mock<IPostureBaselineAdoption>(MockBehavior.Strict);
        var controller = Controller(variation == "storage-not-available" ? null : adoption.Object,
            authenticated: variation != "missing-actor");
        controller.Request.Headers[Header] = variation switch
        {
            "malformed" => new StringValues("not-a-digest"),
            "ambiguous" => new StringValues([Projection, Projection]),
            _ => new StringValues(Projection),
        };
        IActionResult response = await controller.DesignateBaseline(new()
        {
            SnapshotId = Guid.NewGuid(), DesignatedBy = "untrusted-body",
            BaselineKind = variation == "non-security" ? AzureInventoryBaselineKind.Architecture : AzureInventoryBaselineKind.Security,
            Notes = variation == "oversized-notes" ? new string('x', 2001) : null,
        }, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<ObjectResult>(response).StatusCode);
        adoption.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Unknown_observation_is_rejected_without_legacy_fallback()
    {
        Guid snapshot = Guid.NewGuid();
        var adoption = new Mock<IPostureBaselineAdoption>(MockBehavior.Strict);
        adoption.Setup(service => service.AdoptAsync(ProjectScopeKey.From(Scope), snapshot, Projection,
            "authenticated-user", null, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
        var controller = Controller(adoption.Object);
        controller.Request.Headers[Header] = Projection;

        var result = await controller.DesignateBaseline(new()
        {
            SnapshotId = snapshot, BaselineKind = AzureInventoryBaselineKind.Security, DesignatedBy = "legacy-metadata",
        }, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        adoption.VerifyAll();
    }

    [Fact]
    public async Task Browser_payload_without_projection_cannot_create_a_legacy_designation()
    {
        var adoption = new Mock<IPostureBaselineAdoption>(MockBehavior.Strict);
        var metadata = new Mock<IAzureInventoryBaselineService>(MockBehavior.Strict);
        var controller = Controller(adoption.Object, metadata.Object);

        var result = await controller.DesignateBaseline(new()
        {
            SnapshotId = Guid.NewGuid(), BaselineKind = AzureInventoryBaselineKind.Security,
        }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        adoption.VerifyNoOtherCalls();
        metadata.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Legacy_security_designation_never_opts_into_posture_adoption()
    {
        Guid snapshot = Guid.NewGuid();
        Guid designation = Guid.NewGuid();
        var inventory = new Mock<IAzureInventoryBaselineService>(MockBehavior.Strict);
        inventory.Setup(service => service.TryDesignateBaselineAsync(Scope, snapshot, AzureInventoryBaselineKind.Security,
            "legacy-metadata", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventoryBaselineDesignateResult { Succeeded = true, BaselineId = designation });
        var adoption = new Mock<IPostureBaselineAdoption>(MockBehavior.Strict);
        var controller = Controller(adoption.Object, inventory.Object);

        var result = Assert.IsType<OkObjectResult>(await controller.DesignateBaseline(new()
        {
            SnapshotId = snapshot, BaselineKind = AzureInventoryBaselineKind.Security, DesignatedBy = "legacy-metadata",
        }, CancellationToken.None));
        Assert.Equal(designation, Assert.IsType<AzureInventoryBaselineDesignateResult>(result.Value).BaselineId);
        inventory.VerifyAll();
        adoption.VerifyNoOtherCalls();
    }

    private static InfraEvidenceInventoryController Controller(IPostureBaselineAdoption? adoption,
        IAzureInventoryBaselineService? inventory = null, bool authenticated = true)
    {
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(Scope);
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "authenticated-user")],
                authenticated ? "test" : null)),
        };
        return new(inventory ?? new Mock<IAzureInventoryBaselineService>(MockBehavior.Strict).Object,
            Mock.Of<IAzureInventoryDriftClassificationService>(), Mock.Of<IAzureInventoryDriftApprovalService>(),
            Mock.Of<IAzureInventoryDiffNarrativeService>(), scopes.Object, adoption)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };
    }
}
