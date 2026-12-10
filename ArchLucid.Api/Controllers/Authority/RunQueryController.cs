using ArchLucid.Api.Http;
using ArchLucid.Api.Models;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Api.Services.Authority;
using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Application.Runs.Query;
using ArchLucid.Application.Traceability;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>
///     Read-only HTTP API for architecture runs: detail, provenance, decisions, evidence, traces, and list.
/// </summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/architecture")]
[EnableRateLimiting("fixed")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
public sealed partial class RunQueryController(
    IRunGraphQueryService runGraphQueryService,
    IRunFindingsQueryService runFindingsQueryService,
    IRunProvenanceQueryService runProvenanceQueryService,
    IDeploymentConfigurationProvenanceQueryService deploymentConfigurationProvenanceQueryService,
    ISystemicRootCauseCandidateQueryService systemicRootCauseCandidateQueryService,
    ISystemicRootCauseRemediationAdvisoryService systemicRootCauseRemediationAdvisoryService,
    ISystemicRootCauseRemediationPortfolioCompareService systemicRootCauseRemediationPortfolioCompareService,
    ISystemicRemediationAssuranceReceiptQueryService systemicRemediationAssuranceReceiptQueryService,
    ISecondOrderRiskAssuranceReceiptQueryService secondOrderRiskAssuranceReceiptQueryService,
    IDurableRemediationCoverageApplicationService durableRemediationCoverageApplicationService,
    ISystemicRootCauseDurableRemediationQueryService systemicRootCauseDurableRemediationQueryService,
    ITraceabilityBundleExportApplicationService traceabilityBundleExport,
    IAuthorityQueryService authorityQueryService,
    IScopeContextProvider scopeProvider,
    IManifestHashService manifestHashService,
    IArchitectureShareAccessGate architectureShareAccessGate) : ControllerBase
{
    private readonly IArchitectureShareAccessGate _architectureShareAccessGate =
        architectureShareAccessGate ?? throw new ArgumentNullException(nameof(architectureShareAccessGate));
}
