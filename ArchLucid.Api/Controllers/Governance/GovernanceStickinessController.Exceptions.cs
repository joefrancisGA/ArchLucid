using ArchLucid.Api.Attributes;
using ArchLucid.Api.Http.Governance;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.Stickiness;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Governance;

public sealed partial class GovernanceStickinessController
{
    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("risk-exceptions")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(RiskExceptionRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [MutatingAuditExcluded("Audit: IRiskExceptionService logs RiskExceptionCreated via IAuditService.")]
    public async Task<IActionResult> CreateRiskException(
        [FromBody] CreateRiskExceptionRequest? request,
        CancellationToken cancellationToken = default)
    {
        IActionResult? bodyProblem =
            GovernanceStickinessControllerCore.ValidateRequestBodyRequired(request).ToBadRequestProblemOrNull(this);

        if (bodyProblem is not null)
            return bodyProblem;

        IActionResult? createValidation =
            GovernanceStickinessHttpMapper.ValidateCreateRiskException(request!).ToBadRequestProblemOrNull(this);

        if (createValidation is not null)
            return createValidation;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        IActionResult? sealedGuardResult = await EnsureGovernanceDispositionRunSealedManifestAllowedAsync(
            request!.RunId,
            cancellationToken);

        if (sealedGuardResult is not null)
            return sealedGuardResult;

        try
        {
            RiskExceptionRecord record = await _facade.CreateRiskExceptionAsync(request!, cancellationToken);

            return Ok(record);
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
        catch (InvalidOperationException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
        catch (RunNotFoundException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.RunNotFound);
        }
        catch (GoldenManifestVersionNotFoundException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ManifestNotFound);
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
    }

    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("risk-exceptions/{riskExceptionId:guid}/conditional-approval-history")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(RiskExceptionConditionalApprovalHistoryView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [MutatingAuditExcluded("Audit: RiskExceptionConditionalApprovalRecordingService logs RiskExceptionConditionalApprovalRecorded.")]
    public async Task<IActionResult> RecordRiskExceptionConditionalApproval(
        Guid riskExceptionId,
        [FromBody] RecordRiskExceptionConditionalApprovalRequest? request,
        CancellationToken cancellationToken = default)
    {
        IActionResult? bodyProblem =
            GovernanceStickinessControllerCore.ValidateRequestBodyRequired(request).ToBadRequestProblemOrNull(this);

        if (bodyProblem is not null)
            return bodyProblem;

        IActionResult? validation =
            GovernanceStickinessHttpMapper.ValidateRecordRiskExceptionConditionalApproval(request!)
                .ToBadRequestProblemOrNull(this);

        if (validation is not null)
            return validation;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            RiskExceptionConditionalApprovalHistoryView view =
                await _facade.RecordRiskExceptionConditionalApprovalAsync(riskExceptionId, request!, cancellationToken);

            return Ok(view);
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
        catch (InvalidOperationException ex) when (ex is ConditionalApprovalWriterUnavailableException)
        {
            return this.ServiceUnavailableProblem(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
    }

    [HttpGet("risk-exceptions/{riskExceptionId:guid}/conditional-lifecycle")]
    [ProducesResponseType(typeof(ConditionalRiskAcceptanceLifecycleProjection.View), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRiskExceptionConditionalLifecycle(
        Guid riskExceptionId,
        [FromQuery] string findingId,
        [FromServices] ConditionalRiskAcceptanceLifecycleReadService lifecycleReadService,
        CancellationToken cancellationToken = default)
    {
        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            ConditionalRiskAcceptanceLifecycleProjection.View view =
                await lifecycleReadService.GetForRiskExceptionAsync(riskExceptionId, findingId, cancellationToken);

            return Ok(view);
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
    }

    [HttpGet("risk-exceptions/{riskExceptionId:guid}/conditional-approval-history")]
    [ProducesResponseType(typeof(RiskExceptionConditionalApprovalHistoryView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRiskExceptionConditionalApprovalHistory(
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            RiskExceptionConditionalApprovalHistoryView view =
                await _facade.GetRiskExceptionConditionalApprovalHistoryAsync(riskExceptionId, cancellationToken);

            if (view.Status == RiskExceptionConditionalApprovalHistoryStatus.NotFound)
                return this.NotFoundProblem(
                    "Risk exception conditional approval history was not found.",
                    ProblemTypes.ResourceNotFound);

            return Ok(view);
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
        catch (InvalidOperationException)
        {
            return this.NotFoundProblem(
                "Risk exception conditional approval history was not found.",
                ProblemTypes.ResourceNotFound);
        }
    }

    [HttpGet("risk-exceptions")]
    [ProducesResponseType(typeof(IReadOnlyList<RiskExceptionRecord>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ListRiskExceptions(
        [FromQuery] Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        IActionResult? projectIdProblem =
            GovernanceStickinessControllerCore.ValidateProjectScopedQuery(projectId)
                .ToBadRequestProblemOrNull(this);

        if (projectIdProblem is not null)
            return projectIdProblem;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            IReadOnlyList<RiskExceptionRecord> records =
                await _facade.ListRiskExceptionsAsync(projectId, cancellationToken);

            IActionResult? rowGuardResult = await EnsureRiskExceptionRecordsSealedManifestAllowedAsync(
                records,
                cancellationToken).ConfigureAwait(false);

            if (rowGuardResult is not null)
                return rowGuardResult;

            return Ok(records);
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
    }

    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("risk-exceptions/{riskExceptionId:guid}/revoke")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [MutatingAuditExcluded("Audit: IRiskExceptionService logs RiskExceptionRevoked via IAuditService.")]
    public async Task<IActionResult> RevokeRiskException(Guid riskExceptionId, CancellationToken cancellationToken = default)
    {
        IActionResult? routeValidation =
            GovernanceStickinessHttpMapper.ValidateRouteGuid(riskExceptionId, "riskExceptionId")
                .ToBadRequestProblemOrNull(this);

        if (routeValidation is not null)
            return routeValidation;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        IActionResult? sealedGuardResult = await EnsureRiskExceptionRunSealedManifestAllowedAsync(
            riskExceptionId,
            cancellationToken);

        if (sealedGuardResult is not null)
            return sealedGuardResult;

        try
        {
            await _facade.RevokeRiskExceptionAsync(riskExceptionId, cancellationToken);

            return NoContent();
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
        catch (InvalidOperationException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
    }

    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("risk-exceptions/{riskExceptionId:guid}/renew")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(RiskExceptionRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [MutatingAuditExcluded("Audit: IRiskExceptionService logs RiskExceptionRenewed via IAuditService.")]
    public async Task<IActionResult> RenewRiskException(
        Guid riskExceptionId,
        [FromBody] RenewRiskExceptionRequest? request,
        CancellationToken cancellationToken = default)
    {
        IActionResult? bodyProblem =
            GovernanceStickinessControllerCore.ValidateRequestBodyRequired(request).ToBadRequestProblemOrNull(this);

        if (bodyProblem is not null)
            return bodyProblem;

        IActionResult? routeValidation =
            GovernanceStickinessHttpMapper.ValidateRouteGuid(riskExceptionId, "riskExceptionId")
                .ToBadRequestProblemOrNull(this);

        if (routeValidation is not null)
            return routeValidation;

        IActionResult? renewValidation =
            GovernanceStickinessHttpMapper.ValidateRenewRiskException(request!).ToBadRequestProblemOrNull(this);

        if (renewValidation is not null)
            return renewValidation;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        IActionResult? sealedGuardResult = await EnsureRiskExceptionRunSealedManifestAllowedAsync(
            riskExceptionId,
            cancellationToken);

        if (sealedGuardResult is not null)
            return sealedGuardResult;

        try
        {
            RiskExceptionRecord record =
                await _facade.RenewRiskExceptionAsync(riskExceptionId, request!, cancellationToken);

            return Ok(record);
        }
        catch (ArgumentException ex)
        {
            return this.BadRequestProblem(ex.Message, ProblemTypes.ValidationFailed);
        }
        catch (ConflictException ex)
        {
            return MapGovernanceStickinessSealedManifestConflict(ex);
        }
        catch (InvalidOperationException ex)
        {
            return this.NotFoundProblem(ex.Message, ProblemTypes.ResourceNotFound);
        }
    }
}
