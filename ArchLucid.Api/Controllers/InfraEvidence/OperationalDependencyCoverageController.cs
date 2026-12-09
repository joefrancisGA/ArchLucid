using ArchLucid.Api.Attributes;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Host.Core.ProblemDetails;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.InfraEvidence;

[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}")]
[EnableRateLimiting("fixed")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OperationalDependencyCoverageController(
    IScopeContextProvider scopeProvider, IArchitectureShareAccessGate shareAccessGate,
    IAzureInventorySnapshotRepository inventory, IAuthorityQueryService authorityQueries, IManifestHashService manifestHashes,
    IArchitectureDiagramReconciliationRepository reconciliation, IInfraEvidenceRunReadAccess citedRunAccess,
    OperationalDependencyGraphQuery dependencies, OperationalRouteEvidenceReader? routeEvidence = null,
    OperationalContinuityPreviewReader? continuity = null, OperationalDnsCoverageReader? dnsCoverage = null) : ControllerBase
{
    /// <summary>Assessment and evidence drill-down for an authorized architecture review's recorded dependency graph.</summary>
    [HttpGet("runs/{runId:guid}/operational-dependency-coverage")]
    [ProducesResponseType(typeof(OperationalDependencyCoverageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetForRun(Guid runId, [FromQuery] string? serviceId, [FromQuery] string? environment,
        [FromQuery] DateTimeOffset? fromUtc, [FromQuery] DateTimeOffset? toUtc, [FromQuery] string? dependencyClasses,
        CancellationToken cancellationToken, [FromQuery] string? disablePublicAccessOn = null)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);
        if (denied is not null)
            return denied;

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);
            if (anchor is null)
                return Unavailable();

            OperationalDependencyGraph? graph = await dependencies.ReadForArchitectureRunAsync(scope, anchor.Value, cancellationToken);
            return await PresentAsync(graph, serviceId, environment, fromUtc, toUtc, dependencyClasses, disablePublicAccessOn, cancellationToken);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-148: bounded N-1/N-2 contingency preview over an explicit caller-supplied scenario.</summary>
    [MutatingAuditExcluded("Advisory concentration preview; no tenant state mutation.")]
    [HttpPost("runs/{runId:guid}/operational-dependency-concentration/preview")]
    [ProducesResponseType(typeof(OperationalDependencyConcentrationPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PreviewOperationalDependencyConcentrationForRun(
        Guid runId,
        [FromBody] OperationalDependencyConcentrationPreviewRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (denied is not null)
        {
            return denied;
        }

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);

            if (anchor is null)
            {
                return Unavailable();
            }

            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalDependencyConcentrationPreviewResponse? response =
                OperationalDependencyConcentrationAdvisoryService.TryPreview(
                    projectScope,
                    anchor.Value.GraphSnapshotId,
                    request);

            return response is null
                ? this.BadRequestProblem("Concentration preview request is invalid or out of bounds.", ProblemTypes.ValidationFailed)
                : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-148: N-1/N-2 preview from the sealed run dependency graph (explicit completeness gaps).</summary>
    [HttpGet("runs/{runId:guid}/operational-dependency-concentration/graph-preview")]
    [ProducesResponseType(typeof(OperationalDependencyConcentrationGraphPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOperationalDependencyConcentrationGraphPreviewForRun(
        Guid runId,
        [FromQuery] int maxContingencies,
        [FromQuery] bool includeAutoN2Contingencies = false,
        [FromQuery] string? n2UnavailablePairs = null,
        CancellationToken cancellationToken = default)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (denied is not null)
        {
            return denied;
        }

        if (maxContingencies > 24)
        {
            return this.BadRequestProblem("maxContingencies cannot exceed 24.", ProblemTypes.ValidationFailed);
        }

        if (!OperationalDependencyConcentrationGraphPreviewQuery.TryParseExplicitN2Pairs(
                n2UnavailablePairs,
                out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid n2UnavailablePairs.", ProblemTypes.ValidationFailed);
        }

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);

            if (anchor is null)
            {
                return Unavailable();
            }

            OperationalDependencyGraph? graph =
                await dependencies.ReadForArchitectureRunAsync(scope, anchor.Value, cancellationToken);

            if (graph is null)
            {
                return Unavailable();
            }

            int contingencyBudget = OperationalDependencyConcentrationGraphPreviewQuery.NormalizeContingencyBudget(maxContingencies);

            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalDependencyConcentrationGraphPreviewResponse? response =
                OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(
                    projectScope,
                    anchor.Value.GraphSnapshotId,
                    graph,
                    contingencyBudget,
                    includeAutoN2Contingencies,
                    explicitPairs);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-148: graph-preview options via POST body (parity with GET query parameters).</summary>
    [MutatingAuditExcluded("Advisory graph-preview; no tenant state mutation.")]
    [HttpPost("runs/{runId:guid}/operational-dependency-concentration/graph-preview")]
    [ProducesResponseType(typeof(OperationalDependencyConcentrationGraphPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PostOperationalDependencyConcentrationGraphPreviewForRun(
        Guid runId,
        [FromBody] OperationalDependencyConcentrationGraphPreviewOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!OperationalDependencyConcentrationGraphPreviewQuery.TryValidateOptions(
                options,
                out int contingencyBudget,
                out bool includeAutoN2,
                out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid graph-preview options.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (denied is not null)
        {
            return denied;
        }

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);

            if (anchor is null)
            {
                return Unavailable();
            }

            OperationalDependencyGraph? graph =
                await dependencies.ReadForArchitectureRunAsync(scope, anchor.Value, cancellationToken);

            if (graph is null)
            {
                return Unavailable();
            }

            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalDependencyConcentrationGraphPreviewResponse? response =
                OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(
                    projectScope,
                    anchor.Value.GraphSnapshotId,
                    graph,
                    contingencyBudget,
                    includeAutoN2,
                    explicitPairs);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-146: compare recorded DNS/identity failure domains for two dependency-graph nodes on a sealed run.</summary>
    [HttpGet("runs/{runId:guid}/failure-domain-independence")]
    [ProducesResponseType(typeof(FailureDomainIndependenceAdvisoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FailureDomainIndependenceBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetFailureDomainIndependenceForRun(
        Guid runId,
        [FromQuery] string? primaryNodeId,
        [FromQuery] string? standbyNodeId,
        [FromQuery] string? nodePairs,
        [FromQuery] string? requiredClasses,
        CancellationToken cancellationToken)
    {
        if (!FailureDomainIndependenceBatchQuery.TryParseNodePairs(nodePairs, out IReadOnlyList<FailureDomainNodePair> batchPairs, out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid nodePairs.", ProblemTypes.ValidationFailed);
        }

        bool batchMode = batchPairs.Count > 0;

        if (!batchMode && (string.IsNullOrWhiteSpace(primaryNodeId) || string.IsNullOrWhiteSpace(standbyNodeId)))
        {
            return this.BadRequestProblem("Provide primaryNodeId and standbyNodeId, or nodePairs.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (denied is not null)
        {
            return denied;
        }

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);

            if (anchor is null)
            {
                return Unavailable();
            }

            OperationalDependencyGraph? graph =
                await dependencies.ReadForArchitectureRunAsync(scope, anchor.Value, cancellationToken);

            IReadOnlyList<string> required =
                FailureDomainIndependenceAdvisoryService.ParseRequiredClasses(requiredClasses);

            if (batchMode)
            {
                FailureDomainIndependenceBatchResponse? batch =
                    FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraphBatch(graph, batchPairs, required);

                return batch is null ? Unavailable() : Ok(batch);
            }

            FailureDomainIndependenceAdvisoryResponse? response =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(
                    graph,
                    primaryNodeId!.Trim(),
                    standbyNodeId!.Trim(),
                    required);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-146: multi-pair failure-domain batch on a sealed run (POST body parity).</summary>
    [MutatingAuditExcluded("Advisory failure-domain batch; no tenant state mutation.")]
    [HttpPost("runs/{runId:guid}/failure-domain-independence/batch")]
    [ProducesResponseType(typeof(FailureDomainIndependenceBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostFailureDomainIndependenceBatchForRun(
        Guid runId,
        [FromBody] FailureDomainIndependenceBatchRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ScopeContext scope = scopeProvider.GetCurrentScope();
        IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (denied is not null)
        {
            return denied;
        }

        try
        {
            OperationalArchitectureEvidencePin? anchor = await GetSealedRunPinAsync(scope, runId, cancellationToken);

            if (anchor is null)
            {
                return Unavailable();
            }

            OperationalDependencyGraph? graph =
                await dependencies.ReadForArchitectureRunAsync(scope, anchor.Value, cancellationToken);

            IReadOnlyList<string> required =
                FailureDomainIndependenceAdvisoryService.ParseRequiredClasses(request.RequiredClasses);

            FailureDomainIndependenceBatchResponse? batch =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraphBatch(graph, request.NodePairs, required);

            return batch is null ? Unavailable() : Ok(batch);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-148: N-1/N-2 concentration graph preview for an inventory capture (optional declaration attachment).</summary>
    [HttpGet("infra-evidence/snapshots/{snapshotId:guid}/operational-dependency-concentration/graph-preview")]
    [RequiresCommercialTenantTier(TenantTier.Standard)]
    [ProducesResponseType(typeof(OperationalDependencyConcentrationGraphPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetOperationalDependencyConcentrationGraphPreviewForSnapshot(
        Guid snapshotId,
        [FromQuery] int maxContingencies,
        [FromQuery] bool includeAutoN2Contingencies = false,
        [FromQuery] string? n2UnavailablePairs = null,
        [FromQuery] Guid? declarationRunId = null,
        [FromQuery] Guid? declarationGraphId = null,
        CancellationToken cancellationToken = default)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
        {
            return Unavailable();
        }

        if (maxContingencies > 24)
        {
            return this.BadRequestProblem("maxContingencies cannot exceed 24.", ProblemTypes.ValidationFailed);
        }

        if (!OperationalDependencyConcentrationGraphPreviewQuery.TryParseExplicitN2Pairs(
                n2UnavailablePairs,
                out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid n2UnavailablePairs.", ProblemTypes.ValidationFailed);
        }

        AzureInventorySnapshotRecord? header = await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return Unavailable();
        }

        if (declarationRunId.HasValue != declarationGraphId.HasValue || declarationRunId == Guid.Empty || declarationGraphId == Guid.Empty)
        {
            return this.BadRequestProblem("Provide both declarationRunId and declarationGraphId, or omit both.", ProblemTypes.ValidationFailed);
        }

        try
        {
            OperationalArchitectureEvidencePin? declarations = null;

            if (declarationRunId is Guid runId)
            {
                IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

                if (denied is not null)
                {
                    return denied;
                }

                declarations = await GetSealedRunPinAsync(scope, runId, cancellationToken);

                if (declarations is null || declarations.Value.GraphSnapshotId != declarationGraphId)
                {
                    return Unavailable();
                }
            }

            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(
                scope,
                snapshotId,
                reconciliation,
                authorityQueries,
                manifestHashes,
                (citedRunId, ct) => citedRunAccess.CanReadRunAsync(scope, citedRunId, ct),
                cancellationToken);

            OperationalDependencyGraph? graph = declarations is { } pin
                ? await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, pin, cancellationToken)
                : await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, cancellationToken);

            if (graph is null)
            {
                return Unavailable();
            }

            int contingencyBudget = OperationalDependencyConcentrationGraphPreviewQuery.NormalizeContingencyBudget(maxContingencies);

            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalDependencyConcentrationGraphPreviewResponse? response =
                OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(
                    projectScope,
                    snapshotId,
                    graph,
                    contingencyBudget,
                    includeAutoN2Contingencies,
                    explicitPairs);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-148: snapshot graph-preview options via POST body.</summary>
    [MutatingAuditExcluded("Advisory inventory graph-preview; no tenant state mutation.")]
    [HttpPost("infra-evidence/snapshots/{snapshotId:guid}/operational-dependency-concentration/graph-preview")]
    [RequiresCommercialTenantTier(TenantTier.Standard)]
    [ProducesResponseType(typeof(OperationalDependencyConcentrationGraphPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PostOperationalDependencyConcentrationGraphPreviewForSnapshot(
        Guid snapshotId,
        [FromBody] OperationalDependencyConcentrationGraphPreviewOptions options,
        [FromQuery] Guid? declarationRunId = null,
        [FromQuery] Guid? declarationGraphId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!OperationalDependencyConcentrationGraphPreviewQuery.TryValidateOptions(
                options,
                out int contingencyBudget,
                out bool includeAutoN2,
                out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid graph-preview options.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
        {
            return Unavailable();
        }

        if (declarationRunId.HasValue != declarationGraphId.HasValue || declarationRunId == Guid.Empty || declarationGraphId == Guid.Empty)
        {
            return this.BadRequestProblem("Provide both declarationRunId and declarationGraphId, or omit both.", ProblemTypes.ValidationFailed);
        }

        AzureInventorySnapshotRecord? header = await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return Unavailable();
        }

        try
        {
            OperationalArchitectureEvidencePin? declarations = null;

            if (declarationRunId is Guid runId)
            {
                IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

                if (denied is not null)
                {
                    return denied;
                }

                declarations = await GetSealedRunPinAsync(scope, runId, cancellationToken);

                if (declarations is null || declarations.Value.GraphSnapshotId != declarationGraphId)
                {
                    return Unavailable();
                }
            }

            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(
                scope,
                snapshotId,
                reconciliation,
                authorityQueries,
                manifestHashes,
                (citedRunId, ct) => citedRunAccess.CanReadRunAsync(scope, citedRunId, ct),
                cancellationToken);

            OperationalDependencyGraph? graph = declarations is { } pin
                ? await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, pin, cancellationToken)
                : await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, cancellationToken);

            if (graph is null)
            {
                return Unavailable();
            }

            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalDependencyConcentrationGraphPreviewResponse? response =
                OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(
                    projectScope,
                    snapshotId,
                    graph,
                    contingencyBudget,
                    includeAutoN2,
                    explicitPairs);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-146: failure-domain comparison on a SecureNow inventory capture (no sealed architecture run required).</summary>
    [HttpGet("infra-evidence/snapshots/{snapshotId:guid}/failure-domain-independence")]
    [RequiresCommercialTenantTier(TenantTier.Standard)]
    [ProducesResponseType(typeof(FailureDomainIndependenceAdvisoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FailureDomainIndependenceBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetFailureDomainIndependenceForSnapshot(
        Guid snapshotId,
        [FromQuery] string? primaryNodeId,
        [FromQuery] string? standbyNodeId,
        [FromQuery] string? nodePairs,
        [FromQuery] string? requiredClasses,
        [FromQuery] Guid? declarationRunId,
        [FromQuery] Guid? declarationGraphId,
        CancellationToken cancellationToken)
    {
        if (!FailureDomainIndependenceBatchQuery.TryParseNodePairs(nodePairs, out IReadOnlyList<FailureDomainNodePair> batchPairs, out string? parseFailure))
        {
            return this.BadRequestProblem(parseFailure ?? "Invalid nodePairs.", ProblemTypes.ValidationFailed);
        }

        bool batchMode = batchPairs.Count > 0;

        if (!batchMode && (string.IsNullOrWhiteSpace(primaryNodeId) || string.IsNullOrWhiteSpace(standbyNodeId)))
        {
            return this.BadRequestProblem("Provide primaryNodeId and standbyNodeId, or nodePairs.", ProblemTypes.ValidationFailed);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
        {
            return Unavailable();
        }

        AzureInventorySnapshotRecord? header = await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return Unavailable();
        }

        if (declarationRunId.HasValue != declarationGraphId.HasValue || declarationRunId == Guid.Empty || declarationGraphId == Guid.Empty)
        {
            return this.BadRequestProblem("Provide both declarationRunId and declarationGraphId, or omit both.", ProblemTypes.ValidationFailed);
        }

        try
        {
            OperationalArchitectureEvidencePin? declarations = null;

            if (declarationRunId is Guid runId)
            {
                IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

                if (denied is not null)
                {
                    return denied;
                }

                declarations = await GetSealedRunPinAsync(scope, runId, cancellationToken);

                if (declarations is null || declarations.Value.GraphSnapshotId != declarationGraphId)
                {
                    return Unavailable();
                }
            }

            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(
                scope,
                snapshotId,
                reconciliation,
                authorityQueries,
                manifestHashes,
                (citedRunId, ct) => citedRunAccess.CanReadRunAsync(scope, citedRunId, ct),
                cancellationToken);

            OperationalDependencyGraph? graph = declarations is { } pin
                ? await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, pin, cancellationToken)
                : await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, cancellationToken);

            IReadOnlyList<string> required =
                FailureDomainIndependenceAdvisoryService.ParseRequiredClasses(requiredClasses);

            if (batchMode)
            {
                FailureDomainIndependenceBatchResponse? batch =
                    FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraphBatch(graph, batchPairs, required);

                return batch is null ? Unavailable() : Ok(batch);
            }

            FailureDomainIndependenceAdvisoryResponse? response =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(
                    graph,
                    primaryNodeId!.Trim(),
                    standbyNodeId!.Trim(),
                    required);

            return response is null ? Unavailable() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>FND-146: multi-pair failure-domain batch on an inventory capture (POST body parity).</summary>
    [MutatingAuditExcluded("Advisory inventory failure-domain batch; no tenant state mutation.")]
    [HttpPost("infra-evidence/snapshots/{snapshotId:guid}/failure-domain-independence/batch")]
    [RequiresCommercialTenantTier(TenantTier.Standard)]
    [ProducesResponseType(typeof(FailureDomainIndependenceBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostFailureDomainIndependenceBatchForSnapshot(
        Guid snapshotId,
        [FromBody] FailureDomainIndependenceBatchRequest request,
        [FromQuery] Guid? declarationRunId = null,
        [FromQuery] Guid? declarationGraphId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ScopeContext scope = scopeProvider.GetCurrentScope();

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
        {
            return Unavailable();
        }

        AzureInventorySnapshotRecord? header = await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return Unavailable();
        }

        if (declarationRunId.HasValue != declarationGraphId.HasValue || declarationRunId == Guid.Empty || declarationGraphId == Guid.Empty)
        {
            return this.BadRequestProblem("Provide both declarationRunId and declarationGraphId, or omit both.", ProblemTypes.ValidationFailed);
        }

        try
        {
            OperationalArchitectureEvidencePin? declarations = null;

            if (declarationRunId is Guid runId)
            {
                IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

                if (denied is not null)
                {
                    return denied;
                }

                declarations = await GetSealedRunPinAsync(scope, runId, cancellationToken);

                if (declarations is null || declarations.Value.GraphSnapshotId != declarationGraphId)
                {
                    return Unavailable();
                }
            }

            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(
                scope,
                snapshotId,
                reconciliation,
                authorityQueries,
                manifestHashes,
                (citedRunId, ct) => citedRunAccess.CanReadRunAsync(scope, citedRunId, ct),
                cancellationToken);

            OperationalDependencyGraph? graph = declarations is { } pin
                ? await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, pin, cancellationToken)
                : await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, cancellationToken);

            IReadOnlyList<string> required =
                FailureDomainIndependenceAdvisoryService.ParseRequiredClasses(request.RequiredClasses);

            FailureDomainIndependenceBatchResponse? batch =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraphBatch(graph, request.NodePairs, required);

            return batch is null ? Unavailable() : Ok(batch);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    /// <summary>Assessment and evidence drill-down for an authorized SecureNow inventory capture.</summary>
    [HttpGet("infra-evidence/snapshots/{snapshotId:guid}/operational-dependency-coverage")]
    [RequiresCommercialTenantTier(TenantTier.Standard)]
    [ProducesResponseType(typeof(OperationalDependencyCoverageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetForSnapshot(Guid snapshotId, [FromQuery] string? serviceId, [FromQuery] string? environment,
        [FromQuery] DateTimeOffset? fromUtc, [FromQuery] DateTimeOffset? toUtc, [FromQuery] string? dependencyClasses,
        [FromQuery] Guid? declarationRunId, [FromQuery] Guid? declarationGraphId, CancellationToken cancellationToken,
        [FromQuery] string? disablePublicAccessOn = null, [FromQuery] string? removePrivateDnsLink = null)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        // ReadAuthority and CommercialTenantTier bind this operator surface. The evidence exchange gate's
        // SCIM resource verifier only resolves run IDs, not inventory snapshot IDs. Use the native scoped
        // header as the exact inventory resource authorization boundary before reads of citations or details.
        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return Unavailable();

        AzureInventorySnapshotRecord? header = await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);
        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return Unavailable();
        }

        if (declarationRunId.HasValue != declarationGraphId.HasValue || declarationRunId == Guid.Empty || declarationGraphId == Guid.Empty)
            return this.BadRequestProblem("Provide both declarationRunId and declarationGraphId, or omit both.", ProblemTypes.ValidationFailed);

        try
        {
            OperationalArchitectureEvidencePin? declarations = null;
            if (declarationRunId is Guid runId)
            {
                IActionResult? denied = await shareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);
                if (denied is not null)
                    return denied;
                declarations = await GetSealedRunPinAsync(scope, runId, cancellationToken);
                if (declarations is null || declarations.Value.GraphSnapshotId != declarationGraphId)
                    return Unavailable();
            }

            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(scope, snapshotId,
                reconciliation, authorityQueries, manifestHashes, (runId, ct) => citedRunAccess.CanReadRunAsync(scope, runId, ct),
                cancellationToken);
            OperationalDependencyGraph? graph = declarations is { } pin
                ? await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, pin, cancellationToken, disablePublicAccessOn,
                    includeDnsLinkCatalog: serviceId is null, dnsLinkId: removePrivateDnsLink)
                : await dependencies.ReadForSecureNowInventoryAsync(scope, snapshotId, cancellationToken, disablePublicAccessOn,
                    includeDnsLinkCatalog: serviceId is null, dnsLinkId: removePrivateDnsLink);
            return await PresentAsync(graph, serviceId, environment, fromUtc, toUtc, dependencyClasses, disablePublicAccessOn, cancellationToken, removePrivateDnsLink);
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }

    private async Task<OperationalArchitectureEvidencePin?> GetSealedRunPinAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        RunDetailDto? detail = await authorityQueries.GetRunDetailAsync(scope, runId, ct);
        if (detail?.Run is not { GraphSnapshotId: Guid graphId } run || run.RunId != runId
            || run.TenantId != scope.TenantId || run.WorkspaceId != scope.WorkspaceId || run.ScopeProjectId != scope.ProjectId)
        {
            return null;
        }

        if (detail.GoldenManifest is { } manifest)
            SealedManifestReadGuard.EnsureSealedManifestHashMatchesOrThrow(manifest, runId.ToString("D"), manifestHashes);
        return new OperationalArchitectureEvidencePin(runId, graphId);
    }

    private async Task<IActionResult> PresentAsync(OperationalDependencyGraph? graph, string? serviceId, string? environment,
        DateTimeOffset? fromUtc, DateTimeOffset? toUtc, string? dependencyClasses, string? disablePublicAccessOn, CancellationToken ct, string? removePrivateDnsLink = null)
    {
        if (graph is null)
            return Unavailable();

        OperationalDependencyCoverageRequest? request = serviceId is null ? null
            : OperationalDependencyCoverageRequest.TryCreate(serviceId, environment, fromUtc, toUtc, dependencyClasses);
        if ((serviceId is not null && request is null)
            || (serviceId is null && (environment is not null || fromUtc.HasValue || toUtc.HasValue || dependencyClasses is not null)))
        {
            return this.BadRequestProblem("Choose a service, environment, valid UTC observation interval and supported dependency classes.",
                ProblemTypes.ValidationFailed);
        }

        OperationalDependencyCoverageResponse? response =
            dnsCoverage is not null && disablePublicAccessOn is null && removePrivateDnsLink is null
                ? await dnsCoverage.EvaluateAsync(graph, request, ct)
                : OperationalDependencyCoverageEvaluator.Evaluate(graph, request, ct);
        if (response is null)
            return Unavailable();
        if (request is null && graph.PrivateDnsLinks is { } catalog)
            response = response with { PrivateDnsLinks = catalog.Options, PrivateDnsLinksTruncated = catalog.OptionsTruncated };
        if (disablePublicAccessOn is null && removePrivateDnsLink is null)
        {
            if (continuity is not null && request is not null && response.Assessment is { } assessment)
                response = response with { Assessment = await continuity.AppendAsync(graph, request, assessment, ct) };

            return Ok(response);
        }
        if (request is null || response.Assessment is null)
            return this.BadRequestProblem("An impact preview requires a complete coverage selection.", ProblemTypes.ValidationFailed);

        if (removePrivateDnsLink is not null)
        {
            OperationalPrivateDnsLinkImpact? impact = routeEvidence is null
                ? OperationalPrivateDnsLinkSimulation.Evaluate(graph, request, response.Assessment, removePrivateDnsLink, disablePublicAccessOn, ct)
                : await routeEvidence.EvaluateDnsAsync(graph, request, response.Assessment, removePrivateDnsLink, disablePublicAccessOn, ct);
            return impact is null ? Unavailable() : Ok(response with { PrivateDnsLinkSimulation = impact });
        }

        if (disablePublicAccessOn is not null)
        {
            OperationalPublicAccessImpact? simulation = routeEvidence is null || graph.Snapshot.Source != OperationalDependencySource.AzureInventory
                ? OperationalPublicAccessSimulation.Evaluate(graph, request, response.Assessment, disablePublicAccessOn, ct)
                : await routeEvidence.EvaluatePublicAccessAsync(graph, request, response.Assessment, disablePublicAccessOn, ct);
            return simulation is null ? Unavailable() : Ok(response with { PublicAccessSimulation = simulation });
        }

        return Ok(response);
    }

    private IActionResult Unavailable() => this.NotFoundProblem("Dependency coverage is unavailable for this scope or source.",
        ProblemTypes.ResourceNotFound);
}
