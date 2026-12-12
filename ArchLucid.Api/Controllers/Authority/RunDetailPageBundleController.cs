using ArchLucid.Api.Support;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Authorization;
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
    IRunDetailWorkspaceContextBundleReadService workspaceContextBundleReadService,
    IScopeContextProvider scopeProvider,
    IManifestHashService manifestHashService,
    IArchitectureShareAccessGate architectureShareAccessGate) : ControllerBase
{
    private readonly IAuthorityQueryService _queryService =
        queryService ?? throw new ArgumentNullException(nameof(queryService));

    private readonly IRunDetailCriticalPageBundleReadService _criticalPageBundleReadService =
        criticalPageBundleReadService ?? throw new ArgumentNullException(nameof(criticalPageBundleReadService));

    private readonly IRunDetailTimelinesBundleReadService _timelinesBundleReadService =
        timelinesBundleReadService ?? throw new ArgumentNullException(nameof(timelinesBundleReadService));

    private readonly IRunDetailWorkspaceContextBundleReadService _workspaceContextBundleReadService =
        workspaceContextBundleReadService
        ?? throw new ArgumentNullException(nameof(workspaceContextBundleReadService));

    private readonly IScopeContextProvider _scopeProvider =
        scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IArchitectureShareAccessGate _architectureShareAccessGate =
        architectureShareAccessGate ?? throw new ArgumentNullException(nameof(architectureShareAccessGate));
}
