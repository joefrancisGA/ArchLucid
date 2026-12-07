using ArchLucid.Contracts.Architecture;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Runs;
using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Compliance.Loaders;
using ArchLucid.Decisioning.Compliance.Models;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.KnowledgeGraph.Models;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Findings;

/// <summary>Deterministic security-baseline findings from scoped Azure extractor ZIP (TB-2210).</summary>
public sealed class AzureInventorySecurityBaselineFindingEngine(
    IScopeContextProvider scopeContextProvider,
    IAzureExtractorPackageRepository packageRepository,
    IComplianceRulePackProvider rulePackProvider,
    TimeProvider clock,
    IOptions<RoiCostEvidenceFreshnessOptions> freshnessOptions,
    AnalyticalCapabilityRegistry? resourceCapabilities = null) : IEffectfulFindingEngine, AnalyticalCapability.IEngine
{
    public const string RegisteredEngineType = "azure-inventory-security-baseline";
    public static AnalyticalCapability.EngineRelease CapabilityRelease =>
        new(new(AnalyticalCapability.Product.ArchLucid, RegisteredEngineType), 2);

    public static AnalyticalCapability.Declaration DescribeAnalyticalCapability() =>
        AzureInventoryBaselineAnalyticalCapability.Describe();

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAzureExtractorPackageRepository _packageRepository =
        packageRepository ?? throw new ArgumentNullException(nameof(packageRepository));

    private readonly IComplianceRulePackProvider _rulePackProvider =
        rulePackProvider ?? throw new ArgumentNullException(nameof(rulePackProvider));

    private readonly TimeProvider _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    private readonly RoiCostEvidenceFreshnessOptions _freshnessOptions =
        freshnessOptions?.Value ?? throw new ArgumentNullException(nameof(freshnessOptions));

    public string EngineType => RegisteredEngineType;

    public string Category => "Security";

    /// <inheritdoc />
    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(GraphSnapshot graphSnapshot, FindingAnalysisContext? analysisContext,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(graphSnapshot);

        // Missing pinned collection evidence must fail closed, not appear as an empty baseline.
        _ = EffectfulFindingEngineCollectionFreshness.ResolvePinnedCollectionUtcOrThrow(
            analysisContext, CloudProvider.Azure);

        if (EffectfulFindingEngineCollectionFreshness.ShouldSuppressInventoryFindingsForAzure(
                analysisContext,
                _clock.GetUtcNow().UtcDateTime,
                _freshnessOptions.StaleAfterDays))
        {
            analysisContext?.HeldCheckLedger?.RecordResourceCoverageGap();
            return [];
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        AzureExtractorPackageDownloadRecord? download =
            await EffectfulFindingEngineEvidenceLoader.TryResolveAzureDownloadAsync(
                _packageRepository,
                scope,
                analysisContext,
                ct).ConfigureAwait(false);

        if (download is null || download.PackageBytes.Length == 0)
        {
            analysisContext?.HeldCheckLedger?.RecordResourceCoverageGap();
            return [];
        }

        string? resourcesJson = AzureInventoryZipResourcesJsonReader.TryReadResourcesJson(download.PackageBytes);

        if (string.IsNullOrWhiteSpace(resourcesJson))
        {
            analysisContext?.HeldCheckLedger?.RecordResourceCoverageGap();
            return [];
        }

        ComplianceRulePack rulePack = await _rulePackProvider.GetRulePackAsync(ct).ConfigureAwait(false);
        HashSet<string> activeRuleIds = DeclarationSignalPolicyKeyMap.CollectActiveRuleIds(rulePack);

        EventGridEvidenceCompletenessPackageContext eventGridPackage =
            EventGridEvidenceCompletenessPackageContextLoader.Load(download.PackageBytes);

        var coverage = resourceCapabilities is not null
            ? AzureInventoryBaselineResourceCoverage.TryCreate(
                resourceCapabilities,
                scope,
                download.PackageId,
                resourcesJson,
                activeRuleIds,
                eventGridPackage)
            : null;
        Action<System.Text.Json.JsonElement, InventorySecurityBaselineFinding?>? observe = coverage is null ? null : coverage.Record;
        IReadOnlyList<InventorySecurityBaselineFinding> gaps =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson, observe);

        if (resourceCapabilities is not null)
        {
            var report = coverage?.Assess(ct);

            if (report is null || report.HasGap)
                analysisContext?.HeldCheckLedger?.RecordResourceCoverageGap();

            if (report is not null && ResourceAnalysisCoverageProjection.Create(report) is { } detail
                && analysisContext?.HeldCheckLedger is { } ledger)
            {
                var pin = EffectfulFindingEngineEvidenceLoader.ResolvePinnedPin(analysisContext, RunEvidencePackagePinService.AzureProvider);
                var contradictions = report.TrustworthyScope && pin?.PackageId == download.PackageId
                    ? coverage?.BuildRecordedContradictions(analysisContext)
                    : null;

                ledger.RecordResourceCoverage(detail, contradictions);
            }
        }

        InventoryTopologyResourceNodeIndex topologyNodes =
            InventoryTopologyResourceNodeIndex.Build(graphSnapshot, InventoryTopologyCloudProvider.Azure);

        List<Finding> findings = [];

        foreach (InventorySecurityBaselineFinding gap in gaps)
        {
            if (coverage?.IsDisputed(gap) == true
                || !DeclarationSignalPolicyGate.ShouldEmitTheme(gap.ControlFamily, activeRuleIds))
                continue;

            string? policyRuleId = DeclarationSignalPolicyGate.TryGetPolicyRuleId(gap.ControlFamily, activeRuleIds);

            findings.Add(InventorySecurityBaselineFindingMapper.ToFinding(
                gap,
                EngineType,
                "AzureInventorySecurityBaseline",
                "Azure",
                topologyNodes,
                policyRuleId));
        }

        return findings;
    }
}
