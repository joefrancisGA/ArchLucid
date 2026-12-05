using System.Security.Claims;

using ArchLucid.Api.Controllers.Findings;
using ArchLucid.Api.Support;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceContradictionCaseLinkControllerShareAccessTests
{
    private const string FindingId = "retained-pin-finding";
    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    public async Task Missing_finding_id_returns_400_without_share_or_payload_reads(string findingId)
    {
        Harness h = new();

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, findingId, CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        h.Gate.VerifyNoOtherCalls();
        h.AssertNoEvidenceReads();
    }

    [Fact]
    public async Task Finding_id_over_max_length_returns_400_without_share_or_payload_reads()
    {
        Harness h = new();
        string tooLong = new('f', 129);

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, tooLong, CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        h.Gate.VerifyNoOtherCalls();
        h.AssertNoEvidenceReads();
    }

    [Fact]
    public async Task Denied_share_never_hydrates_run_or_case_link()
    {
        Harness h = new();
        NotFoundResult denial = new();
        h.Gate.Setup(g => g.EnsureRunReadAllowedAsync(h.Controller, h.Controller.User, Scope, RunId,
            CancellationToken.None)).ReturnsAsync((IActionResult?)denial);

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, FindingId, CancellationToken.None))
            .Should().BeSameAs(denial);

        h.Gate.Verify(g => g.EnsureRunReadAllowedAsync(h.Controller, h.Controller.User, Scope, RunId,
            CancellationToken.None), Times.Once);
        h.Gate.VerifyNoOtherCalls();
        h.AssertNoEvidenceReads();
    }

    [Fact]
    public async Task Failed_seal_never_invokes_case_link_query()
    {
        Harness h = new();
        h.AllowShare();
        ManifestDocument manifest = new() { RunId = RunId, ManifestHash = "sealed" };
        h.Authority.Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = manifest });
        h.Hash.Setup(x => x.ComputeHash(manifest)).Returns("tampered");

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, FindingId, CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);

        h.Authority.Verify(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None), Times.Once);
        h.Authorization.VerifyNoOtherCalls();
        h.CaseLink.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Missing_run_after_seal_check_returns_404_without_case_link()
    {
        Harness h = new();
        h.AllowShare();
        RunDetailDto unsealed = new() { GoldenManifest = null };
        MockSequence sequence = new();
        h.Authority.InSequence(sequence).Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync(unsealed);
        h.Authority.InSequence(sequence).Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync((RunDetailDto?)null);

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, FindingId, CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        h.Authority.Verify(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None), Times.Exactly(2));
        h.Authorization.VerifyNoOtherCalls();
        h.CaseLink.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Authorized_path_passes_admin_flag_into_case_link_query(bool adminAllowed)
    {
        Harness h = new();
        h.AllowShare();
        RunDetailDto detail = new() { GoldenManifest = null };
        EvidenceContradictionEngineeringCaseLinkResponse link = new(
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            "/eng/impacts");
        MockSequence sequence = new();
        h.Authority.InSequence(sequence).Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync(detail);
        h.Authority.InSequence(sequence).Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync(detail);
        h.Authorization.InSequence(sequence).Setup(a => a.AuthorizeAsync(
                h.Controller.User, null, ArchLucidPolicies.AdminAuthority))
            .ReturnsAsync(adminAllowed ? AuthorizationResult.Success() : AuthorizationResult.Failed());
        h.CaseLink.InSequence(sequence).Setup(c => c.TryGetAsync(
                Scope,
                adminAllowed,
                detail,
                FindingId,
                CancellationToken.None))
            .ReturnsAsync(link);

        OkObjectResult ok = (await h.Controller.GetEngineeringCaseLinkAsync(RunId, " " + FindingId + " ",
            CancellationToken.None)).Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeSameAs(link);
        h.CaseLink.Verify(c => c.TryGetAsync(Scope, adminAllowed, detail, FindingId, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task No_matching_pin_returns_404_after_authorized_hydration()
    {
        Harness h = new();
        h.AllowShare();
        h.AllowAdmin();
        RunDetailDto detail = new() { GoldenManifest = null };
        h.Authority.Setup(q => q.GetRunDetailAsync(Scope, RunId, CancellationToken.None))
            .ReturnsAsync(detail);
        h.CaseLink.Setup(c => c.TryGetAsync(Scope, true, detail, FindingId, CancellationToken.None))
            .ReturnsAsync((EvidenceContradictionEngineeringCaseLinkResponse?)null);

        (await h.Controller.GetEngineeringCaseLinkAsync(RunId, FindingId, CancellationToken.None))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        h.CaseLink.Verify(c => c.TryGetAsync(Scope, true, detail, FindingId, CancellationToken.None), Times.Once);
    }

    private sealed class Harness
    {
        public Mock<IAuthorityQueryService> Authority { get; } = new(MockBehavior.Strict);
        public Mock<IEvidenceContradictionEngineeringCaseLinkQuery> CaseLink { get; } = new(MockBehavior.Strict);
        public Mock<IArchitectureShareAccessGate> Gate { get; } = new(MockBehavior.Strict);
        public Mock<IManifestHashService> Hash { get; } = new(MockBehavior.Strict);
        public Mock<IAuthorizationService> Authorization { get; } = new(MockBehavior.Strict);
        public EvidenceContradictionCaseLinkController Controller { get; }

        public Harness()
        {
            Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
            scopes.Setup(s => s.GetCurrentScope()).Returns(Scope);
            Controller = new EvidenceContradictionCaseLinkController(
                Authority.Object,
                CaseLink.Object,
                scopes.Object,
                Hash.Object,
                Gate.Object,
                Authorization.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("Test")) },
                },
            };
        }

        public void AllowShare() => Gate.Setup(g => g.EnsureRunReadAllowedAsync(
            Controller, Controller.User, Scope, RunId, CancellationToken.None)).ReturnsAsync((IActionResult?)null);

        public void AllowAdmin() => Authorization.Setup(a => a.AuthorizeAsync(
            Controller.User, null, ArchLucidPolicies.AdminAuthority)).ReturnsAsync(AuthorizationResult.Success());

        public void AssertNoEvidenceReads()
        {
            Authority.VerifyNoOtherCalls();
            Hash.VerifyNoOtherCalls();
            Authorization.VerifyNoOtherCalls();
            CaseLink.VerifyNoOtherCalls();
        }
    }
}