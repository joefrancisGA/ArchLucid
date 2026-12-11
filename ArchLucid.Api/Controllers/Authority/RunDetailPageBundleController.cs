using ArchLucid.Api.Support;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings.FindingVerification;

using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>Run detail page bundles to collapse first-paint and timeline fan-out.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/authority/reviews/{runId:guid}")]
[EnableRateLimiting("fixed")]
public sealed partial class RunDetailPageBundleController(
    IAuthorityQueryService queryService,
    IRunDetailCriticalPageBundleReadService criticalPageBundleReadService,
    IRunDetailTimelinesBundleReadService timelinesBundleReadService,
    IRunDetailWorkspacePriorCompareReadService workspacePriorCompareReadService,
    IArtifactQueryService artifactQueryService,
    IFindingVerificationReportQueryService findingVerificationReportQueryService,
    IScopeContextProvider scopeProvider,
    IManifestHashService manifestHashService,
    IConfiguration configuration,
    IArchitectureShareAccessGate architectureShareAccessGate,
    ILogger<RunDetailPageBundleController> logger) : ControllerBase
{
    private const int DeferredProjectRunTake = 60;
    private readonly IAuthorityQueryService _queryService =
        queryService ?? throw new ArgumentNullException(nameof(queryService));

    private readonly IRunDetailCriticalPageBundleReadService _criticalPageBundleReadService =
        criticalPageBundleReadService ?? throw new ArgumentNullException(nameof(criticalPageBundleReadService));

    private readonly IArtifactQueryService _artifactQueryService =
        artifactQueryService ?? throw new ArgumentNullException(nameof(artifactQueryService));

    private readonly IFindingVerificationReportQueryService _findingVerificationReportQueryService =
        findingVerificationReportQueryService
        ?? throw new ArgumentNullException(nameof(findingVerificationReportQueryService));

    private readonly IRunDetailTimelinesBundleReadService _timelinesBundleReadService =
        timelinesBundleReadService ?? throw new ArgumentNullException(nameof(timelinesBundleReadService));

    private readonly IRunDetailWorkspacePriorCompareReadService _workspacePriorCompareReadService =
        workspacePriorCompareReadService
        ?? throw new ArgumentNullException(nameof(workspacePriorCompareReadService));

    private readonly IScopeContextProvider _scopeProvider =
        scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IConfiguration _configuration =
        configuration ?? throw new ArgumentNullException(nameof(configuration));

    private readonly IArchitectureShareAccessGate _architectureShareAccessGate =
        architectureShareAccessGate ?? throw new ArgumentNullException(nameof(architectureShareAccessGate));

    private readonly ILogger<RunDetailPageBundleController> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));
}
