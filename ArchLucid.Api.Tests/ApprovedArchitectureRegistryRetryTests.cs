using System.Security.Claims;
using System.Text.Json;

using ArchLucid.Api.Controllers.Governance;
using ArchLucid.Api.Models.ApprovedArchitectureRegistry;
using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Transactions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ApprovedArchitectureRegistryRetryTests
{
    private readonly InMemoryApprovedArchitectureRegistryRepository _repository = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly ScopeContext _scope = new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    [Fact]
    public async Task Concurrent_keyed_create_replays_one_entry_and_audit_and_rejects_payload_mismatch()
    {
        ApprovedArchitectureRegistryController first = CreateController(_scope);
        ApprovedArchitectureRegistryController second = CreateController(_scope);
        var request = new CreateApprovedArchitectureRegistryEntryRequest
        {
            DisplayName = "Golden data flow",
            TechnologyName = "Managed SQL",
            Summary = "Approved for this workspace",
        };

        IActionResult[] responses = await Task.WhenAll(
            Task.Run(() => first.CreateEntry(request, CancellationToken.None)),
            Task.Run(() => second.CreateEntry(request, CancellationToken.None)));

        CreatedResult one = Assert.IsType<CreatedResult>(responses[0]);
        CreatedResult two = Assert.IsType<CreatedResult>(responses[1]);
        Assert.Equal(one.Location, two.Location);
        Assert.Equal(1, new[] { first, second }.Count(c => c.Response.Headers["X-Idempotency-Replayed"] == "true"));

        request.Summary = "Changed body";
        IActionResult conflict = await CreateController(_scope).CreateEntry(request, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<ObjectResult>(conflict).StatusCode);
        var entries = await _repository.ListAsync(_scope, CancellationToken.None);
        Assert.Equal("Approved for this workspace", Assert.Single(entries).Summary);
        _audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.ApprovedArchitectureRegistryEntryCreated),
            It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Key_reuse_cannot_replay_another_scope_or_caller()
    {
        ScopeContext sibling = new()
        {
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };
        var request = new CreateApprovedArchitectureRegistryEntryRequest { DisplayName = "Golden flow", TechnologyName = "Queue" };
        CreatedResult first = Assert.IsType<CreatedResult>(await CreateController(_scope).CreateEntry(request, CancellationToken.None));
        CreatedResult otherScope = Assert.IsType<CreatedResult>(
            await CreateController(sibling).CreateEntry(request, CancellationToken.None));
        CreatedResult otherActor = Assert.IsType<CreatedResult>(
            await CreateController(_scope, actorId: "another-author").CreateEntry(request, CancellationToken.None));

        Assert.NotEqual(first.Location, otherScope.Location);
        Assert.NotEqual(first.Location, otherActor.Location);
        Assert.Equal(2, (await _repository.ListAsync(_scope, CancellationToken.None)).Count);
        Assert.Single(await _repository.ListAsync(sibling, CancellationToken.None));
    }

    [Fact]
    public async Task Repeated_retire_preserves_first_timestamp_and_emits_one_transition_audit()
    {
        ApprovedArchitectureRegistryController first = CreateController(_scope);
        var request = new CreateApprovedArchitectureRegistryEntryRequest { DisplayName = "Golden flow", TechnologyName = "Queue" };
        CreatedResult created = Assert.IsType<CreatedResult>(await first.CreateEntry(request, CancellationToken.None));
        var entry = Assert.IsType<ApprovedArchitectureRegistryEntryResponse>(created.Value);
        Guid entryId = Guid.Parse(entry.EntryId);
        OkObjectResult retiredResult = Assert.IsType<OkObjectResult>(await first.RetireEntry(entryId, CancellationToken.None));
        OkObjectResult replayResult = Assert.IsType<OkObjectResult>(
            await CreateController(_scope).RetireEntry(entryId, CancellationToken.None));

        var retired = Assert.IsType<ApprovedArchitectureRegistryEntryResponse>(retiredResult.Value);
        var replay = Assert.IsType<ApprovedArchitectureRegistryEntryResponse>(replayResult.Value);
        Assert.Equal(nameof(ApprovedArchitectureRegistryEntryStatus.Retired), retired.Status);
        Assert.Equal(retired.UpdatedUtc, replay.UpdatedUtc);
        _audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.ApprovedArchitectureRegistryEntryRetired),
            It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Keyed_create_replayed_after_retirement_returns_original_receipt_without_reopening_entry()
    {
        var request = new CreateApprovedArchitectureRegistryEntryRequest
        {
            DisplayName = "Golden flow",
            TechnologyName = "Queue",
            Summary = "Original receipt",
        };
        ApprovedArchitectureRegistryController author = CreateController(_scope);
        CreatedResult original = Assert.IsType<CreatedResult>(await author.CreateEntry(request, CancellationToken.None));
        var response = Assert.IsType<ApprovedArchitectureRegistryEntryResponse>(original.Value);
        Guid entryId = Guid.Parse(response.EntryId);
        Assert.IsType<OkObjectResult>(await author.RetireEntry(entryId, CancellationToken.None));

        ApprovedArchitectureRegistryController retry = CreateController(_scope);
        CreatedResult replayed = Assert.IsType<CreatedResult>(await retry.CreateEntry(request, CancellationToken.None));
        Assert.Equal(original.Location, replayed.Location);
        Assert.Equal("true", retry.Response.Headers["X-Idempotency-Replayed"].ToString());
        Assert.Equal(JsonSerializer.Serialize(original.Value), JsonSerializer.Serialize(replayed.Value));
        Assert.Equal(ApprovedArchitectureRegistryEntryStatus.Retired,
            Assert.Single(await _repository.ListAsync(_scope, CancellationToken.None)).Status);
        _audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.ApprovedArchitectureRegistryEntryCreated),
            It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private ApprovedArchitectureRegistryController CreateController(ScopeContext scope, string actorId = "author")
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);
        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActor()).Returns("Same display name");

        ApprovedArchitectureRegistryController controller = new(
            new ApprovedArchitectureRegistryService(_repository, TimeProvider.System),
            scopeProvider.Object,
            _audit.Object,
            actor.Object,
            new InMemoryArchLucidUnitOfWorkFactory())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("oid", actorId)], "TestBearer"));
        controller.Request.Headers["Idempotency-Key"] = "registry-request";

        return controller;
    }
}
