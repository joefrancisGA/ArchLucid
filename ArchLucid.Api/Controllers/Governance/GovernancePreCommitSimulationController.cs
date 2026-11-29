using System.Text.Json;

using ArchLucid.Api.Attributes;
using ArchLucid.Api.Http;
using ArchLucid.Api.Http.Governance;
using ArchLucid.Api.Models;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Models;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Governance;

/// <summary>Pre-finalize governance gate simulation against persisted findings plus optional synthetic injections.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/governance/pre-finalize")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed partial class GovernancePreCommitSimulationController(
    IPreCommitGovernanceGate gate,
    IPreFinalizeChecklistService preFinalizeChecklistService,
    IFinalizeReadinessService finalizeReadinessService,
    IActorContext actorContext,
    IAuditService auditService,
    IRunRepository runRepository,
    IScopeContextProvider scopeContextProvider,
    ITenantRepository tenantRepository,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService) : ControllerBase
{
    private readonly IActorContext _actorContext =
        actorContext ?? throw new ArgumentNullException(nameof(actorContext));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ITenantRepository _tenantRepository =
        tenantRepository ?? throw new ArgumentNullException(nameof(tenantRepository));

    private (string ActorUserId, string ActorUserName) GetAuditActorFields()
    {
        // AuditService replaces ActorUserId with NameIdentifier unless ExplicitActor is set.
        string actorUserId = _actorContext.GetActorId();
        string actorUserName = User?.Identity?.Name ?? actorUserId;

        return (actorUserId, actorUserName);
    }

    private async Task<IActionResult?> RequireTenantAndWorkspaceOrNotFoundAsync(CancellationToken cancellationToken)
    {
        (IActionResult? problem, _) = await TenantWorkspaceScopePreflight.RequireTenantAndWorkspaceAsync(
            this,
            _scopeContextProvider,
            _tenantRepository,
            cancellationToken).ConfigureAwait(false);

        return problem;
    }
    // idempotency-posture: dry-run-no-persist
    [HttpGet("checklist/{runId}")]
    [ProducesResponseType(typeof(PreFinalizeChecklistResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetChecklistAsync(
        [FromRoute] string runId,
        CancellationToken cancellationToken = default)
    {
        IActionResult? runIdValidation =
            GovernanceApprovalRequestsHttpMapper.ValidateGovernanceRunId(runId)
                .ToBadRequestProblemOrNull(this);

        if (runIdValidation is not null)
            return runIdValidation;

        if (!TryParseRunId(runId, out string runIdNormalized))
            return this.BadRequestProblem($"Run ID '{runId.Trim()}' is not valid.", ProblemTypes.ValidationFailed);

        if (Guid.Parse(runIdNormalized) == Guid.Empty)
            return this.BadRequestProblem("Run ID is not valid.", ProblemTypes.ValidationFailed);

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            Guid runGuid = Guid.Parse(runIdNormalized);
            ScopeContext scope = _scopeContextProvider.GetCurrentScope();
            RunRecord? run = await _runRepository
                .GetByIdAsync(scope, runGuid, cancellationToken)
                .ConfigureAwait(false);

            if (run is null)
            {
                return this.NotFoundProblem(
                    $"Run '{runIdNormalized}' was not found.",
                    ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult =
                await EnsurePreCommitSimulationSealedManifestAllowedAsync(runGuid, scope, cancellationToken);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            PreFinalizeChecklistResult checklist =
                await preFinalizeChecklistService.BuildAsync(runIdNormalized, cancellationToken);

            return Ok(checklist);
        }
        catch (ConflictException ex)
        {
            return MapPreCommitSimulationSealedManifestConflict(ex);
        }
    }

    // idempotency-posture: dry-run-no-persist
    [HttpGet("readiness/{runId}")]
    [ProducesResponseType(typeof(FinalizeReadinessResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetReadinessAsync(
        [FromRoute] string runId,
        [FromQuery] IReadOnlyList<string>? acknowledgedAssumptionIds = null,
        CancellationToken cancellationToken = default)
    {
        IActionResult? runIdValidation =
            GovernanceApprovalRequestsHttpMapper.ValidateGovernanceRunId(runId)
                .ToBadRequestProblemOrNull(this);

        if (runIdValidation is not null)
            return runIdValidation;

        if (!TryParseRunId(runId, out string runIdNormalized))
            return this.BadRequestProblem($"Run ID '{runId.Trim()}' is not valid.", ProblemTypes.ValidationFailed);

        if (Guid.Parse(runIdNormalized) == Guid.Empty)
            return this.BadRequestProblem("Run ID is not valid.", ProblemTypes.ValidationFailed);

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            Guid runGuid = Guid.Parse(runIdNormalized);
            ScopeContext scope = _scopeContextProvider.GetCurrentScope();
            RunRecord? run = await _runRepository
                .GetByIdAsync(scope, runGuid, cancellationToken)
                .ConfigureAwait(false);

            if (run is null)
            {
                return this.NotFoundProblem(
                    $"Run '{runIdNormalized}' was not found.",
                    ProblemTypes.RunNotFound);
            }

            // Readiness is a scoped read before first seal. Keep fail-closed verification for
            // every header with a seal indicator, including inconsistent committed headers.
            if (run.GoldenManifestId.HasValue
                || !string.IsNullOrWhiteSpace(run.CurrentManifestVersion)
                || string.Equals(run.LegacyRunStatus, nameof(ArchitectureRunStatus.Committed), StringComparison.OrdinalIgnoreCase))
            {
                IActionResult? sealedGuardResult =
                    await EnsurePreCommitSimulationSealedManifestAllowedAsync(runGuid, scope, cancellationToken);

                if (sealedGuardResult is not null)
                    return sealedGuardResult;
            }

            FinalizeReadinessResult readiness = await finalizeReadinessService
                .BuildAsync(runIdNormalized, acknowledgedAssumptionIds, cancellationToken)
                .ConfigureAwait(false);

            return Ok(readiness);
        }
        catch (ConflictException ex)
        {
            return MapPreCommitSimulationSealedManifestConflict(ex);
        }
    }

    // idempotency-posture: dry-run-no-persist
    [HttpPost("simulate")]
    [ProducesResponseType(typeof(PreCommitGateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SimulateAsync(
        [FromBody] PreCommitSyntheticSimulationRequest? body,
        CancellationToken cancellationToken = default)
    {
        if (body is null)

            return this.BadRequestProblem("Request body is required.", ProblemTypes.RequestBodyRequired);

        IActionResult? runIdValidation =
            GovernanceApprovalRequestsHttpMapper.ValidateGovernanceRunId(body.RunId)
                .ToBadRequestProblemOrNull(this);

        if (runIdValidation is not null)
            return runIdValidation;

        if (!TryParseRunId(body.RunId, out string runIdNormalized))
            return this.BadRequestProblem(
                $"Run ID '{body.RunId.Trim()}' is not valid.",
                ProblemTypes.ValidationFailed);

        if (Guid.Parse(runIdNormalized) == Guid.Empty)
            return this.BadRequestProblem("Run ID is not valid.", ProblemTypes.ValidationFailed);

        if (body.SyntheticCount < 0)
            return this.BadRequestProblem("syntheticCount must be non-negative.", ProblemTypes.ValidationFailed);

        if (body.SyntheticCount > PreCommitSyntheticSimulationRequest.MaxSyntheticCount)
        {
            return this.BadRequestProblem(
                $"syntheticCount must be at most {PreCommitSyntheticSimulationRequest.MaxSyntheticCount}.",
                ProblemTypes.ValidationFailed);
        }

        IActionResult? simulationValidation =
            PreCommitSyntheticSimulationHttpMapper.Validate(body).ToBadRequestProblemOrNull(this);

        if (simulationValidation is not null)
            return simulationValidation;

        IActionResult? tenantProblem = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken).ConfigureAwait(false);

        if (tenantProblem is not null)
            return tenantProblem;

        try
        {
            Guid runGuid = Guid.Parse(runIdNormalized);
            ScopeContext scope = _scopeContextProvider.GetCurrentScope();
            RunRecord? run = await _runRepository
                .GetByIdAsync(scope, runGuid, cancellationToken)
                .ConfigureAwait(false);

            if (run is null)
            {
                return this.NotFoundProblem(
                    $"Run '{runIdNormalized}' was not found.",
                    ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult =
                await EnsurePreCommitSimulationSealedManifestAllowedAsync(runGuid, scope, cancellationToken);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            PreCommitGateResult outcome = await gate.SimulateSyntheticFindingsAsync(
                runIdNormalized,
                body.SyntheticSeverity,
                body.SyntheticCount,
                cancellationToken);

            Guid? auditRunId = runGuid;
            (string actorUserId, string actorUserName) = GetAuditActorFields();

            await auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.GovernancePreCommitSimulationEvaluated,
                    RunId = auditRunId,
                    ExplicitActor = true,
                    ActorUserId = actorUserId,
                    ActorUserName = actorUserName,
                    DataJson = JsonSerializer.Serialize(new
                    {
                        runId = runIdNormalized,
                        syntheticSeverity = body.SyntheticSeverity,
                        syntheticCount = body.SyntheticCount,
                        blocked = outcome.Blocked,
                        warnOnly = outcome.WarnOnly,
                        reason = outcome.Reason,
                        policyPackId = outcome.PolicyPackId,
                        minimumBlockingSeverity = outcome.MinimumBlockingSeverity,
                        blockingFindingIdCount = outcome.BlockingFindingIds.Count,
                        blockingFindingIdsSample = outcome.BlockingFindingIds.Take(10).ToArray(),
                        warningsCount = outcome.Warnings.Count
                    })
                },
                cancellationToken);

            return Ok(outcome);
        }
        catch (ConflictException ex)
        {
            return MapPreCommitSimulationSealedManifestConflict(ex);
        }
    }

    /// <remarks>
    ///     Accepts <c>guid</c> or compact <see cref="string" /> form used elsewhere in orchestration tooling.
    /// </remarks>
    private static bool TryParseRunId(string raw, out string normalizedId)
    {
        normalizedId = GovernanceRunIdNormalizer.Normalize(raw);

        if (normalizedId.Length == 0)
            return false;

        return Guid.TryParse(normalizedId, out Guid parsed) && parsed != Guid.Empty;
    }
}
