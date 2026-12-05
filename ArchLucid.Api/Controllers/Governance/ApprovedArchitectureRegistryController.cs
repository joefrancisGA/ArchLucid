using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Http;
using ArchLucid.Api.Models.ApprovedArchitectureRegistry;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Persistence.Serialization;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Governance;

/// <summary>Tenant-authored approved-architecture / approved-technology registry for golden-path references.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/approved-architecture-registry")]
[EnableRateLimiting("fixed")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
public sealed class ApprovedArchitectureRegistryController(
    IApprovedArchitectureRegistryService registryService,
    IScopeContextProvider scopeContextProvider,
    IAuditService auditService,
    IActorContext actorContext,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory) : ControllerBase
{
    private readonly IApprovedArchitectureRegistryService _registryService =
        registryService ?? throw new ArgumentNullException(nameof(registryService));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IActorContext _actorContext =
        actorContext ?? throw new ArgumentNullException(nameof(actorContext));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(ApprovedArchitectureRegistryListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListEntries(CancellationToken cancellationToken)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        IReadOnlyList<ApprovedArchitectureRegistryEntry> entries =
            await _registryService.ListAsync(scope, cancellationToken);

        ApprovedArchitectureRegistryListResponse response = new()
        {
            Entries = entries.Select(ApprovedArchitectureRegistryEntryMapper.ToResponse).ToList(),
        };

        return Ok(response);
    }

    // idempotency-posture: explicit-idempotency-key
    [HttpPost]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(ApprovedArchitectureRegistryEntryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateEntry(
        [FromBody] CreateApprovedArchitectureRegistryEntryRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
            return this.BadRequestProblem("Request body is required.", ProblemTypes.ValidationFailed);

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        string actor = _actorContext.GetActor();
        Guid entryId = Guid.NewGuid();

        if (Request.Headers.TryGetValue("Idempotency-Key", out var rawKey))
        {
            string key = rawKey.ToString().Trim();

            if (rawKey.Count != 1 || key.Length == 0 || key.Length > ArchitectureRunIdempotencyHashing.MaxIdempotencyKeyLength)
                return this.BadRequestProblem("Supply a single valid Idempotency-Key.", ProblemTypes.ValidationFailed);

            string? actorKey = User.Identity?.IsAuthenticated == true ? HttpActorContext.TryGetJwtActorId(User) : null;

            if (actorKey is null)
                return this.BadRequestProblem("A stable JWT caller is required for keyed creation.", ProblemTypes.ValidationFailed);

            entryId = GetKeyedEntryId(scope, actorKey, key);
        }

        try
        {
            await using IArchLucidUnitOfWork work = await _unitOfWorkFactory.CreateAsync(cancellationToken);
            (ApprovedArchitectureRegistryEntry? created, bool changed) =
                await _registryService.CreateAsync(scope, request, entryId, work, cancellationToken);

            if (created is null)
                return this.BadRequestProblem("Idempotency-Key was already used with different entry data.", ProblemTypes.ValidationFailed);

            if (changed)
            {
                await _auditService.LogAsync(
                    new AuditEvent
                    {
                        EventType = AuditEventTypes.ApprovedArchitectureRegistryEntryCreated,
                        ActorUserId = actor,
                        ActorUserName = actor,
                        TenantId = scope.TenantId,
                        WorkspaceId = scope.WorkspaceId,
                        ProjectId = scope.ProjectId,
                        CorrelationId = HttpContext.TraceIdentifier,
                        DataJson = JsonSerializer.Serialize(
                            new { entryId = created.EntryId, displayName = created.DisplayName, technologyName = created.TechnologyName },
                            AuditJsonSerializationOptions.Instance),
                    },
                    work,
                    cancellationToken);
            }

            await work.CommitAsync(cancellationToken);

            if (!changed)
                Response.Headers["X-Idempotency-Replayed"] = "true";

            return Created(
                $"v1/approved-architecture-registry/{created.EntryId:D}",
                ApprovedArchitectureRegistryEntryMapper.ToResponse(created));
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
    }

    // idempotency-posture: naturally-idempotent
    [HttpPost("{entryId:guid}/retire")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(ApprovedArchitectureRegistryEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetireEntry(
        [FromRoute] Guid entryId,
        CancellationToken cancellationToken)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        try
        {
            await using IArchLucidUnitOfWork work = await _unitOfWorkFactory.CreateAsync(cancellationToken);
            (ApprovedArchitectureRegistryEntry retired, bool changed) =
                await _registryService.RetireAsync(scope, entryId, work, cancellationToken);

            if (changed)
            {
                string auditActor = _actorContext.GetActor();

                await _auditService.LogAsync(
                    new AuditEvent
                    {
                        EventType = AuditEventTypes.ApprovedArchitectureRegistryEntryRetired,
                        ActorUserId = auditActor,
                        ActorUserName = auditActor,
                        TenantId = scope.TenantId,
                        WorkspaceId = scope.WorkspaceId,
                        ProjectId = scope.ProjectId,
                        CorrelationId = HttpContext.TraceIdentifier,
                        DataJson = JsonSerializer.Serialize(
                            new { entryId = retired.EntryId, status = retired.Status.ToString() },
                            AuditJsonSerializationOptions.Instance),
                    },
                    work,
                    cancellationToken);
            }

            await work.CommitAsync(cancellationToken);

            return Ok(ApprovedArchitectureRegistryEntryMapper.ToResponse(retired));
        }
        catch (ApprovedArchitectureRegistryEntryNotFoundException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
    }

    private static Guid GetKeyedEntryId(ScopeContext scope, string actor, string key)
    {
        string[] input = ["approved-architecture-registry:create:v1", scope.TenantId.ToString("D"),
            scope.WorkspaceId.ToString("D"), scope.ProjectId.ToString("D"), actor, key];
        byte[] sha = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input));

        return new Guid(sha.AsSpan(0, 16));
    }
}
