using ArchLucid.Application.Analysis;
using ArchLucid.Application.Exports.ArchitectureReviewBoard;
using ArchLucid.Application.Manifests;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Pilots;
using ArchLucid.Application.Roi;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Exports;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Roi;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.Exports;

/// <summary>One-click sponsor packet: manifest summary, findings, ROI basis labels, decisions, portfolio signals.</summary>
public sealed class SponsorReviewPacketBuilder(
    IRunDetailQueryService runDetailQueryService,
    ISponsorRoiSummaryService SponsorRoiSummaryService,
    IArchitectureDecisionRegisterService decisionRegisterService,
    IScopeContextProvider scopeContextProvider,
    ITenantRepository tenantRepository,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IGraphSnapshotRepository graphSnapshotRepository,
    IAgentExecutionTraceRepository agentExecutionTraceRepository,
    IFindingReviewTrailRepository findingReviewTrailRepository,
    IConfiguration configuration,
    IRunRepository runRepository,
    IArchitectureInventoryBindingRepository architectureInventoryBindingRepository) : ISponsorReviewPacketBuilder
{
    private readonly IRunDetailQueryService _runDetailQueryService =
        runDetailQueryService ?? throw new ArgumentNullException(nameof(runDetailQueryService));

    private readonly ISponsorRoiSummaryService _SponsorRoiSummaryService =
        SponsorRoiSummaryService ?? throw new ArgumentNullException(nameof(SponsorRoiSummaryService));

    private readonly IArchitectureDecisionRegisterService _decisionRegisterService =
        decisionRegisterService ?? throw new ArgumentNullException(nameof(decisionRegisterService));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ITenantRepository _tenantRepository =
        tenantRepository ?? throw new ArgumentNullException(nameof(tenantRepository));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IGraphSnapshotRepository _graphSnapshotRepository =
        graphSnapshotRepository ?? throw new ArgumentNullException(nameof(graphSnapshotRepository));
    private readonly IAgentExecutionTraceRepository _agentExecutionTraceRepository =
        agentExecutionTraceRepository ?? throw new ArgumentNullException(nameof(agentExecutionTraceRepository));

    private readonly IFindingReviewTrailRepository _findingReviewTrailRepository =
        findingReviewTrailRepository ?? throw new ArgumentNullException(nameof(findingReviewTrailRepository));

    private readonly IConfiguration _configuration =
        configuration ?? throw new ArgumentNullException(nameof(configuration));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IArchitectureInventoryBindingRepository _architectureInventoryBindingRepository =
        architectureInventoryBindingRepository ?? throw new ArgumentNullException(nameof(architectureInventoryBindingRepository));

    public async Task<string?> BuildMarkdownAsync(string runId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        ArchitectureRunDetail? detail = await _runDetailQueryService.GetRunDetailAsync(runId.Trim(), cancellationToken);

        if (detail is null)
            return null;

        if (!detail.IsCommitted || detail.HasBrokenManifestReference)
            return null;

        AuthorityLifecycleCompareExportGuard.EnsureCompleteOrThrow(detail, runId.Trim());

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        if (Guid.TryParse(runId.Trim(), out Guid runGuid))
        {
            await RunExportSealedManifestHashGuard.EnsureRunSealedManifestHashOrThrowAsync(
                runId.Trim(),
                scope,
                _authorityQueryService,
                _manifestHashService,
                cancellationToken);

            await ManifestDecisionReceiptExportBinder.EnsureSealedExportReceiptVerifiedOrThrowAsync(
                runGuid,
                runId.Trim(),
                _authorityQueryService,
                _manifestHashService,
                scope,
                cancellationToken);
        }

        FindingsSnapshot? sealedFindingsSnapshot = null;
        if (Guid.TryParse(runId.Trim(), out Guid runGuidForSnapshot))
        {
            RunDetailDto? exportDetail = await _authorityQueryService
                .GetRunDetailForExportAsync(scope, runGuidForSnapshot, cancellationToken)
                .ConfigureAwait(false);

            sealedFindingsSnapshot = exportDetail?.FindingsSnapshot;
        }

        SponsorRoiSummaryResponse roiSummary =
            await _SponsorRoiSummaryService.BuildAsync(cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ArchitectureFinding> topFindings =
            ArchitectureReviewBoardExportDocumentFactory.SelectRunSummaryTopFindings(detail, maxCount: 5);

        List<string> topTitles = topFindings
            .Select(SponsorReviewPacketExportHonestyCopy.FormatTopFindingTitle)
            .ToList();

        string SponsorReport = BuildDeterministicSponsorReport(detail, topFindings);
        TopDecisionsExportSlice topDecisions = await BuildTopDecisionsAsync(runId.Trim(), sealedFindingsSnapshot, cancellationToken)
            .ConfigureAwait(false);
        SponsorReviewPacketPortfolioSignals portfolioSignals =
            SponsorReviewPacketPortfolioSignalsFactory.Create(roiSummary);
        int omittedPortfolioNextActions = Math.Max(0, portfolioSignals.NextActions.Count - 5);

        string? activeTrialExportNotice = await ActiveTrialExportNoticeResolver
            .ResolveAsync(_scopeContextProvider, _tenantRepository, cancellationToken)
            .ConfigureAwait(false);
        CareerExportCoverageHonestyInput careerExportHonesty = await CareerExportCoverageHonestyMaterialLoader.LoadAsync(
            detail,
            _authorityQueryService,
            _graphSnapshotRepository,
            _agentExecutionTraceRepository,
            scope,
            workingDesk: true,
            _configuration,
            cancellationToken,
            _runRepository,
            _architectureInventoryBindingRepository);

        CareerArtifactExportCompletenessGate.EnsureCanExportFromHonestyMaterial(careerExportHonesty);

        IReadOnlyList<FindingArchitectRestatementExportRow> architectRestatements =
            await FindingArchitectRestatementExportMaterialLoader.LoadForRunAsync(
                detail,
                _findingReviewTrailRepository,
                scope,
                cancellationToken);

        return SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            SponsorReport,
            topTitles,
            roiSummary,
            TimeProvider.System.UtcNowDateTime(),
            topDecisions.Rows,
            portfolioSignals,
            activeTrialExportNotice,
            careerExportHonesty,
            architectRestatements,
            topDecisions.OmittedCount,
            omittedPortfolioNextActions,
            sealedFindingsSnapshot?.Findings.Count,
            topDecisions.ReviewIdNotGuid);
    }

    private sealed record TopDecisionsExportSlice(
        IReadOnlyList<SponsorReviewPacketDecisionRow> Rows,
        int OmittedCount,
        bool ReviewIdNotGuid = false);

    private static string BuildDeterministicSponsorReport(
        ArchitectureRunDetail detail,
        IReadOnlyList<ArchitectureFinding> topFindings)
    {
        int critical = topFindings.Count(static f => f.Severity == FindingSeverity.Critical);
        int errorSeverity = topFindings.Count(static f => f.Severity == FindingSeverity.Error);

        string systemName = ArchitectureManifestMarkdownSummaryExport.FormatSystemNameForSummary(
            detail.Manifest?.SystemName);

        string committedStatusClause = detail.Manifest is not null
            ? "has a stored manifest"
            : "does not have a stored manifest on this export";

        return
            $"Architecture review for {systemName} {committedStatusClause} with {critical} critical and {errorSeverity} Error-severity findings in the first-five preview "
            + "(Critical and Error only within that five-item preview; Warning, Info, and findings whose severity was not stored are outside those counts). "
            + "Use the ROI basis by disposition section to separate estimated potential from realized remediated value before sponsor sign-off.";
    }

    private async Task<TopDecisionsExportSlice> BuildTopDecisionsAsync(
        string runId,
        FindingsSnapshot? sealedFindings,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(runId.Trim(), out Guid runGuid))
            return new TopDecisionsExportSlice([], 0, ReviewIdNotGuid: true);

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        ArchitectureDecisionRegisterResponse register = await _decisionRegisterService
            .GetRegisterAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, maxRows: 25, filters: null, cancellationToken)
            .ConfigureAwait(false);

        List<ArchitectureDecisionRegisterEntry> runDecisions = register.Decisions
            .Where(entry => entry.RunId == runGuid)
            .ToList();

        List<SponsorReviewPacketDecisionRow> rows = [];

        foreach (ArchitectureDecisionRegisterEntry entry in runDecisions.Take(5))
        {
            rows.Add(new SponsorReviewPacketDecisionRow
            {
                Title = entry.Title,
                Category = entry.Category,
                SelectedOption = entry.SelectedOption,
                ConfidenceLabel = SponsorReviewPacketExportHonestyCopy.FormatDecisionConfidenceLabel(
                    entry.BuyerConfidenceSource,
                    entry.ConfidenceSource,
                    entry.Confidence),
                EvidenceHref = ResolveFindingInspectHref(runGuid, entry.SupportingFindingIds, sealedFindings),
                SupportingFindingIdsSummary =
                    SponsorReviewPacketExportHonestyCopy.FormatSupportingFindingIdsSummary(entry.SupportingFindingIds),
                Rationale = entry.Rationale,
            });
        }

        int omitted = Math.Max(0, runDecisions.Count - rows.Count);

        return new TopDecisionsExportSlice(rows, omitted);
    }

    internal static string ResolveFindingInspectHref(
        Guid runId, IReadOnlyList<string> supportingIds, FindingsSnapshot? sealedFindings)
    {
        if (sealedFindings is null || sealedFindings.RunId != runId || sealedFindings.CoverageOutputUnavailable)
            return string.Empty;

        HashSet<string> storedIds = sealedFindings.Findings.Select(f => f.FindingId).ToHashSet(StringComparer.Ordinal);
        string? matched = supportingIds.FirstOrDefault(id => !string.IsNullOrWhiteSpace(id) && storedIds.Contains(id));
        return matched is null
            ? string.Empty
            : $"/architecture/reviews/{runId:D}/findings/{Uri.EscapeDataString(matched)}/evidence-trace";
    }
}
