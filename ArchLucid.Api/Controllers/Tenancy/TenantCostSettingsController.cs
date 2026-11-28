using System.Text.Json;

using ArchLucid.Api.Models.Tenancy;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Roi;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Roi;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Roi;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.Tenancy;

/// <summary>
///     Per-tenant ROI cost assumptions used when computing <c>EstimatedUsdSavings</c> on pilot deltas and sponsor ROI
///     summaries.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/tenant/cost-settings")]
public sealed class TenantCostSettingsController(
    ITenantCostSettingsRepository repository,
    IScopeContextProvider scopeProvider,
    IAuditService auditService,
    IActorContext actorContext,
    IOptions<ValueReportComputationOptions> computationOptions,
    ITenantRepository tenantRepository) : ControllerBase
{
    private readonly ITenantRepository _tenantRepository =
        tenantRepository ?? throw new ArgumentNullException(nameof(tenantRepository));
    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IActorContext _actorContext =
        actorContext ?? throw new ArgumentNullException(nameof(actorContext));

    private readonly ValueReportComputationOptions _defaults =
        computationOptions?.Value ?? throw new ArgumentNullException(nameof(computationOptions));

    private readonly ITenantCostSettingsRepository _repository =
        repository ?? throw new ArgumentNullException(nameof(repository));

    private readonly IScopeContextProvider _scopeProvider =
        scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

    [HttpGet]
    [Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
    [ProducesResponseType(typeof(TenantCostSettingsGetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        ScopeContext scope = _scopeProvider.GetCurrentScope();
        TenantRecord? tenant = await _tenantRepository.GetByIdAsync(scope.TenantId, cancellationToken);

        if (tenant is null)
            return this.NotFoundProblem("Tenant not found.", ProblemTypes.ResourceNotFound);

        TenantCostSettingsRecord? row = await _repository.TryGetAsync(scope.TenantId, cancellationToken);

        return Ok(ProjectResponse(row));
    }

    // Tenant-scoped configuration write: admin-only. Reads stay ReadAuthority because ROI and value-report
    // surfaces consume the effective rates for non-admin personas (for example Sponsor ROI summaries).
    [HttpPut]
    [Authorize(Policy = ArchLucidPolicies.AdminAuthority)]
    [ProducesResponseType(typeof(TenantCostSettingsGetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PutAsync(
        [FromBody] TenantCostSettingsPutRequest? body,
        CancellationToken cancellationToken)
    {
        if (body is null)
            return this.BadRequestProblem("Request body is required.", ProblemTypes.RequestBodyRequired);

        // SQL rounds both amounts to cents and requires the stored values to be positive.
        const decimal minimumRoundingToOneCent = 0.005m;

        if (body.ArchitectHourlyRateUsd is < minimumRoundingToOneCent or > 10_000m)
        {
            return this.BadRequestProblem(
                "Architect hourly rate must round to at least $0.01 and be at most $10,000.",
                ProblemTypes.ValidationFailed);
        }

        if (body.AverageIncidentCostUsd is < minimumRoundingToOneCent or > 10_000_000m)
        {
            return this.BadRequestProblem(
                "Average incident cost must round to at least $0.01 and be at most $10,000,000.",
                ProblemTypes.ValidationFailed);
        }

        if (body.EaDiscountPercentage is { } percentage)
        {
            if (percentage is < 0m or > 100m)
            {
                return this.BadRequestProblem(
                    "EA discount percentage must be between 0 and 100 (inclusive).",
                    ProblemTypes.ValidationFailed);
            }
        }
        else if (body.EaDiscountMultiplier is { } multiplier)
        {
            // The persisted multiplier has four decimal places and must stay positive after rounding.
            const decimal minimumRoundingToPositiveMultiplier = 0.00005m;

            if (multiplier is < minimumRoundingToPositiveMultiplier or > 1m)
            {
                return this.BadRequestProblem(
                    "EA discount multiplier must round to at least 0.0001 and be at most 1.",
                    ProblemTypes.ValidationFailed);
            }
        }

        ScopeContext scope = _scopeProvider.GetCurrentScope();
        TenantRecord? tenant = await _tenantRepository.GetByIdAsync(scope.TenantId, cancellationToken);

        if (tenant is null)
            return this.NotFoundProblem("Tenant not found.", ProblemTypes.ResourceNotFound);

        TenantCostSettingsRecord? existing =
            await _repository.TryGetAsync(scope.TenantId, cancellationToken).ConfigureAwait(false);

        decimal eaDiscountMultiplier = ResolveEaDiscountMultiplier(body, existing);

        // AuditService replaces ActorUserId with NameIdentifier unless ExplicitActor is set.
        string actorUserId = _actorContext.GetActorId();
        string actorUserName = User?.Identity?.Name ?? actorUserId;
        DateTimeOffset updatedUtc = TimeProvider.System.GetUtcNow();

        TenantCostSettingsRecord record = new()
        {
            TenantId = scope.TenantId,
            // Match the stored cents before projecting the response or comparing an identical retry.
            ArchitectHourlyRateUsd = decimal.Round(body.ArchitectHourlyRateUsd, 2, MidpointRounding.AwayFromZero),
            AverageIncidentCostUsd = decimal.Round(body.AverageIncidentCostUsd, 2, MidpointRounding.AwayFromZero),
            EaDiscountMultiplier = eaDiscountMultiplier,
            UpdatedUtc = updatedUtc,
            UpdatedByActorId = actorUserId,
        };

        await _repository.UpsertAsync(record, cancellationToken);

        bool isIdenticalRetry = existing is not null
            && existing.ArchitectHourlyRateUsd == record.ArchitectHourlyRateUsd
            && existing.AverageIncidentCostUsd == record.AverageIncidentCostUsd
            && existing.EaDiscountMultiplier == record.EaDiscountMultiplier;

        if (!isIdenticalRetry)
        {
            await _auditService.LogAsync(
            new AuditEvent
            {
                EventType = AuditEventTypes.TenantCostSettingsUpdated,
                ExplicitActor = true,
                ActorUserId = actorUserId,
                ActorUserName = actorUserName,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                DataJson = JsonSerializer.Serialize(
                    new
                    {
                        architectHourlyRateUsd = record.ArchitectHourlyRateUsd,
                        averageIncidentCostUsd = record.AverageIncidentCostUsd,
                        eaDiscountMultiplier = record.EaDiscountMultiplier,
                        savingsPricingBasis = SponsorRoiSavingsPricingBasis.Resolve(record.EaDiscountMultiplier),
                        updatedUtc = updatedUtc,
                    }),
            },
            cancellationToken);
        }

        return Ok(ProjectResponse(record));
    }

    private TenantCostSettingsGetResponse ProjectResponse(TenantCostSettingsRecord? row)
    {
        if (row is null)
        {
            return new TenantCostSettingsGetResponse
            {
                ArchitectHourlyRateUsd = _defaults.FullyLoadedArchitectHourlyUsd,
                AverageIncidentCostUsd = _defaults.DefaultAverageIncidentCostUsd,
                EaDiscountMultiplier = 1.0m,
                EaDiscountPercentage = 0m,
                IsTenantConfigured = false,
                UpdatedUtc = null,
            };
        }

        decimal multiplier = row.EaDiscountMultiplier <= 0m ? 1.0m : row.EaDiscountMultiplier;

        return new TenantCostSettingsGetResponse
        {
            ArchitectHourlyRateUsd = row.ArchitectHourlyRateUsd,
            AverageIncidentCostUsd = row.AverageIncidentCostUsd,
            EaDiscountMultiplier = multiplier,
            EaDiscountPercentage = TenantEaDiscountMath.PercentageFromMultiplier(multiplier),
            IsTenantConfigured = true,
            UpdatedUtc = row.UpdatedUtc,
        };
    }

    private static decimal ResolveEaDiscountMultiplier(
        TenantCostSettingsPutRequest body,
        TenantCostSettingsRecord? existing)
    {
        if (body.EaDiscountPercentage is { } percentage)
            return TenantEaDiscountMath.MultiplierFromPercentage(percentage);

        if (body.EaDiscountMultiplier is { } multiplier)
            return decimal.Round(multiplier, 4, MidpointRounding.AwayFromZero);

        if (existing is not null && existing.EaDiscountMultiplier > 0m)
            return existing.EaDiscountMultiplier;

        return 1.0m;
    }
}
