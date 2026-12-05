using System.Text.Json;

using ArchLucid.Api.Http;
using ArchLucid.Api.Models.ApprovedArchitectureRegistry;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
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
    IActorContext actorContext) : ControllerBase
{
    private readonly IApprovedArchitectureRegistryService _registryService =
        registryService ?? throw new ArgumentNullException(nameof(registryService));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IActorContext _actorContext =
        actorContext ?? throw new ArgumentNullException(nameof(actorContext));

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

    // idempotency-posture: operator-documented-safe-retry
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

        try
        {
            ApprovedArchitectureRegistryEntry created =
                await _registryService.CreateAsync(scope, request, cancellationToken);

            string auditActor = _actorContext.GetActor();

            await _auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.ApprovedArchitectureRegistryEntryCreated,
                    ActorUserId = auditActor,
                    ActorUserName = auditActor,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    CorrelationId = HttpContext.TraceIdentifier,
                    DataJson = JsonSerializer.Serialize(
                        new
                        {
                            entryId = created.EntryId,
                            displayName = created.DisplayName,
                            technologyName = created.TechnologyName,
                        },
                        AuditJsonSerializationOptions.Instance),
                },
                cancellationToken);

            return Created(
                $"v1/approved-architecture-registry/{created.EntryId:D}",
                ApprovedArchitectureRegistryEntryMapper.ToResponse(created));
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
    }

    // idempotency-posture: operator-documented-safe-retry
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
            ApprovedArchitectureRegistryEntry retired =
                await _registryService.RetireAsync(scope, entryId, cancellationToken);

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
                cancellationToken);

            return Ok(ApprovedArchitectureRegistryEntryMapper.ToResponse(retired));
        }
        catch (ApprovedArchitectureRegistryEntryNotFoundException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
    }
}
