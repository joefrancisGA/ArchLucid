using ArchLucid.Api.Attributes;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.OperationalSecurity;

[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/operational-security/paths")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed class OperationalSecurityPathsController(
    ISecurityEvidencePathInspectorQueryService pathInspectorQueryService,
    IAttackerSecurityStateTraceQueryService attackerSecurityStateTraceQueryService,
    ISecurityEvidencePathRankQueryService pathRankQueryService,
    ISecurityEvidencePathReportQueryService pathReportQueryService,
    ISecurityEvidencePathExplanationService pathExplanationService,
    ISecureNowPilotPathDispositionService pilotPathDispositionService,
    IScopeContextProvider scopeProvider,
    IActorContext actorContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<SecurityEvidencePathSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> ListPaths(
        [FromQuery] Guid? snapshotId,
        [FromQuery] PathKind? pathKind,
        [FromQuery] PathConfidenceBand? confidenceBand,
        [FromQuery] Guid? cloudResourceId,
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageSize > PaginationDefaults.MaxPageSize)
        {
            return this.PayloadTooLargeProblem(
                $"pageSize cannot exceed {PaginationDefaults.MaxPageSize}.",
                ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        PagedResponse<SecurityEvidencePathSummaryResponse> response = await pathInspectorQueryService.ListPathsAsync(
            scope,
            snapshotId,
            pathKind,
            confidenceBand,
            cloudResourceId,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    /// <summary>Returns the scoped attack-path report or downloads that same report as JSON.</summary>
    [HttpGet("report")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(SecurityEvidencePathReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackPathReport(
        [FromQuery] Guid snapshotId,
        [FromQuery] bool download = false,
        CancellationToken cancellationToken = default)
    {
        if (snapshotId == Guid.Empty)
        {
            return this.BadRequestProblem("snapshotId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecurityEvidencePathReportResponse? report = await pathReportQueryService.TryGetReportAsync(
            scope,
            snapshotId,
            cancellationToken);

        if (report is null || report.SnapshotId != snapshotId)
        {
            return this.NotFoundProblem(
                "Azure inventory snapshot was not found.",
                ProblemTypes.ResourceNotFound);
        }

        if (!download)
            return Ok(report);

        // Use the same MVC JSON settings and scoped response as the report, without rewriting its evidence.
        Response.Headers.ContentDisposition = $"attachment; filename=\"securenow-attack-path-report-{snapshotId:N}.json\"";
        return new JsonResult(report);
    }

    [HttpGet("ranked")]
    [ProducesResponseType(typeof(SecurityEvidencePathRankedPageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> ListRankedPaths(
        [FromQuery] Guid? snapshotId,
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageSize > PaginationDefaults.MaxPageSize)
        {
            return this.PayloadTooLargeProblem(
                $"pageSize cannot exceed {PaginationDefaults.MaxPageSize}.",
                ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecurityEvidencePathRankedPageResponse response = await pathRankQueryService.ListRankedPathsAsync(
            scope,
            snapshotId,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{pathId:guid}/rank")]
    [ProducesResponseType(typeof(SecurityEvidencePathRankDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPathRank(
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecurityEvidencePathRankDetailResponse? rank = await pathRankQueryService.TryGetPathRankAsync(
            scope,
            pathId,
            cancellationToken);

        if (rank is null)
        {
            return this.NotFoundProblem(
                "Security evidence path rank was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(rank);
    }

    [HttpGet("{pathId:guid}")]
    [ProducesResponseType(typeof(SecurityEvidencePathDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPathDetail(
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecurityEvidencePathDetailResponse? detail = await pathInspectorQueryService.TryGetPathDetailAsync(
            scope,
            pathId,
            cancellationToken);

        if (detail is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(detail);
    }

    [HttpGet("{pathId:guid}/attacker-state-trace")]
    [ProducesResponseType(typeof(AttackerSecurityStateTraceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackerStateTrace(
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        AttackerSecurityStateTraceResponse? trace = await attackerSecurityStateTraceQueryService.TryGetTraceAsync(
            scope,
            pathId,
            cancellationToken);

        if (trace is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(trace);
    }

    [HttpGet("{pathId:guid}/attacker-state-transition-evaluation")]
    [ProducesResponseType(typeof(AttackerSecurityStateTraceEvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackerStateTransitionEvaluation(
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        AttackerSecurityStateTraceEvaluationResponse? evaluation =
            await attackerSecurityStateTraceQueryService.TryGetTraceEvaluationAsync(
                scope,
                pathId,
                cancellationToken);

        if (evaluation is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(evaluation);
    }

    [HttpGet("{pathId:guid}/attacker-state-path-feasibility")]
    [ProducesResponseType(typeof(AttackerSecurityStatePathFeasibilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackerStatePathFeasibility(
        Guid pathId,
        [FromQuery] string? goalNodeId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        AttackerSecurityStatePathFeasibilityResponse? feasibility =
            await attackerSecurityStateTraceQueryService.TryGetPathFeasibilityAsync(
                scope,
                pathId,
                goalNodeId,
                cancellationToken);

        if (feasibility is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(feasibility);
    }

    [HttpGet("{pathId:guid}/attacker-state-bounded-reachability")]
    [ProducesResponseType(typeof(AttackerSecurityStateBoundedReachabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackerStateBoundedReachability(
        Guid pathId,
        [FromQuery] string? goalNodeId,
        [FromQuery] int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        AttackerSecurityStateBoundedReachabilityResponse? reachability =
            await attackerSecurityStateTraceQueryService.TryGetBoundedReachabilityAsync(
                scope,
                pathId,
                goalNodeId,
                maxExpansions,
                cancellationToken);

        if (reachability is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(reachability);
    }

    [HttpGet("{pathId:guid}/attacker-state-path-authority")]
    [ProducesResponseType(typeof(AttackerSecurityStatePathAuthorityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttackerStatePathAuthority(
        Guid pathId,
        [FromQuery] int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        AttackerSecurityStatePathAuthorityResponse? authority =
            await attackerSecurityStateTraceQueryService.TryGetPathAuthorityGateAsync(
                scope,
                pathId,
                maxExpansions,
                cancellationToken);

        if (authority is null)
        {
            return this.NotFoundProblem(
                "Security evidence path was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(authority);
    }

    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("{pathId:guid}/explanations")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [MutatingAuditExcluded("Path explanations are persisted AiInference artifacts with cited hop evidence refs.")]
    [ProducesResponseType(typeof(SecurityEvidencePathExplanationResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BuildPathExplanation(
        Guid pathId,
        [FromBody] BuildSecurityEvidencePathExplanationRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        if (request is null)
        {
            return this.BadRequestProblem("Request body is required.", ProblemTypes.RequestBodyRequired);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecurityEvidencePathExplanationResult result = await pathExplanationService.TryBuildExplanationAsync(
            scope,
            pathId,
            request.UseSimulator,
            request.AllowInsufficientEvidence,
            cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
            {
                return this.NotFoundProblem(result.ErrorMessage, ProblemTypes.ResourceNotFound);
            }

            return this.BadRequestProblem(
                result.ErrorMessage ?? "Path explanation generation failed.",
                ProblemTypes.ValidationFailed);
        }

        return Ok(new SecurityEvidencePathExplanationResultResponse
        {
            Succeeded = true,
            Explanation = result.Explanation is null
                ? null
                : SecurityEvidencePathExplanationBuilder.MapResponse(result.Explanation),
        });
    }

    [HttpGet("{pathId:guid}/pilot-disposition")]
    [ProducesResponseType(typeof(SecureNowPilotPathDispositionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPilotPathDisposition(
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        SecureNowPilotPathDispositionResponse? disposition = await pilotPathDispositionService.TryGetLatestAsync(
            scope,
            pathId,
            cancellationToken);

        if (disposition is null)
        {
            return this.NotFoundProblem(
                "Pilot path disposition was not found.",
                ProblemTypes.ResourceNotFound);
        }

        return Ok(disposition);
    }

    // idempotency-posture: operator-documented-safe-retry
    [HttpPut("{pathId:guid}/pilot-disposition")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [MutatingAuditExcluded("Audit: SecureNowPilotPathDispositionService logs save via IAuditService.")]
    [ProducesResponseType(typeof(SecureNowPilotPathDispositionSaveResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SavePilotPathDisposition(
        Guid pathId,
        [FromBody] SecureNowPilotPathDispositionWriteRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (pathId == Guid.Empty)
        {
            return this.BadRequestProblem("PathId is required.", ProblemTypes.ValidationFailed);
        }

        if (request is null)
        {
            return this.BadRequestProblem("Request body is required.", ProblemTypes.RequestBodyRequired);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();
        string actorId = actorContext.GetActorId();

        SecureNowPilotPathDispositionSaveResult result = await pilotPathDispositionService.SaveAsync(
            scope,
            pathId,
            request,
            actorId,
            cancellationToken);

        if (!result.Succeeded)
        {
            string message = result.ErrorMessage ?? "Pilot path disposition save failed.";

            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return this.NotFoundProblem(message, ProblemTypes.ResourceNotFound);
            }

            return this.BadRequestProblem(message, ProblemTypes.ValidationFailed);
        }

        return Ok(result);
    }
}
