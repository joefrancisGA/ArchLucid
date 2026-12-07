using System.Text.Json;

using ArchLucid.Application;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Llm.Redaction;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

public sealed class SecurityEvidencePathExplanationService(
    ISecurityEvidencePathRepository pathRepository,
    ISecurityEvidenceCutPointRepository cutPointRepository,
    ISecurityEvidencePathExplanationRepository explanationRepository,
    IAgentCompletionClient llm,
    IPromptRedactor promptRedactor,
    ILogger<SecurityEvidencePathExplanationService> logger,
    ISecurityEvidencePathRankRepository? rankRepository = null,
    IAzureInventorySnapshotRepository? snapshotRepository = null,
    TimeProvider? timeProvider = null,
    IOptions<ArchitectureIntelligencePipelineOptions>? verificationOptions = null,
    ILlmCostEstimator? costEstimator = null,
    IIndependentProviderQualityObserver? qualityObserver = null,
    IAuditService? verificationAudit = null) : ISecurityEvidencePathExplanationService
{
    public const int PathExplanationMaxOutputTokens = 800;

    private readonly SemanticVerificationBudget _verificationBudget = new(
        verificationOptions?.Value ?? new(), costEstimator);

    private const string ExplanationSystemPrompt =
        "You are an enterprise cloud security architect summarizing a cited SecureNow architect path. "
        + "Return ONLY JSON with keys executiveSummary, businessImpactHypotheses, proposedRemediation, citedEvidenceRefs, "
        + "and optional publicNetworkAccessDisabledHopOrdinal, storageMinimumTls12HopOrdinal, or storageSharedKeyAccessDisabledHopOrdinal. "
        + "Use ONLY allowedEvidenceRefs for citedEvidenceRefs. "
        + "If proposing that an Azure resource has public network access disabled, put its hop ordinal in "
        + "publicNetworkAccessDisabledHopOrdinal. Use a hop marked hasInventoryResource with a cited evidence reference. "
        + "To propose that an Azure Storage account has configured minimum TLS exactly 1.2, use storageMinimumTls12HopOrdinal with a cited inventory hop instead. "
        + "For an explicit Azure Storage allowSharedKeyAccess=false claim, use storageSharedKeyAccessDisabledHopOrdinal with a cited inventory hop. "
        + "Use at most one structured setting per explanation. Keep setting claims out of free text and never infer live TLS enforcement. "
        + "Do not invent Azure ARM resource ids, hops, snapshot rows, ExactMatch patterns, or ObservedFact claims. "
        + "Business impact lines must be explicit hypotheses (AiInference), not observed traffic or exfiltration.";

    public async Task<SecurityEvidencePathExplanationResult> TryBuildExplanationAsync(
        ScopeContext scope,
        Guid pathId,
        bool useSimulator,
        bool allowInsufficientEvidence,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        try
        {
            SecurityEvidencePathRecord? path =
                await pathRepository.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

            if (path is null || path.PathId != pathId || path.TenantId != scope.TenantId ||
                path.WorkspaceId != scope.WorkspaceId || path.ProjectId != scope.ProjectId)
            {
                return new SecurityEvidencePathExplanationResult
                {
                    Succeeded = false,
                    ErrorMessage = "Security evidence path was not found in the current scope.",
                };
            }

            if (path.PathConfidenceBand == PathConfidenceBand.InsufficientEvidence && !allowInsufficientEvidence)
            {
                return new SecurityEvidencePathExplanationResult
                {
                    Succeeded = false,
                    ErrorMessage =
                        "Path explanation generation is skipped for InsufficientEvidence paths unless allowInsufficientEvidence is true.",
                };
            }

            IReadOnlyList<SecurityEvidencePathHopRecord> hops =
                await pathRepository.ListHopsByPathInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

            if (hops.Count == 0)
            {
                return new SecurityEvidencePathExplanationResult
                {
                    Succeeded = false,
                    ErrorMessage = "Path explanation generation requires at least one hop.",
                };
            }

            IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints =
                await cutPointRepository.ListByPathIdInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

            bool usesStoredReachability = path.PathKind == PathKind.IntendedReachability;
            IReadOnlyList<string> allowedEvidenceRefs =
                SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(pathId, hops, cutPoints);
            string rankContext = await BuildRankContextAsync(scope, path, rankRepository, cancellationToken);

            HashSet<string> allowedArmIds = SecurityEvidencePathExplanationValidator.CollectAllowedArmIds(hops);
            SecurityEvidencePathExplanationTemplateResponse explanationTemplate =
                SecurityEvidencePathExplanationTemplateBuilder.Build(path, hops, cutPoints);

            SecurityEvidencePathExplanationContent content;
            IIndependentProviderQualitySample? qualitySample = null;
            IndependentProviderClaimOutcome claimOutcome = IndependentProviderClaimOutcome.Unknown;
            bool material = path.CrownJewelAssertionId.HasValue;
            ProvenanceKind provenanceKind;
            string? simulatorLabel = null;
            string? modelOutputRejection = null;

            if (useSimulator)
            {
                content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                    path,
                    hops,
                    cutPoints,
                    allowedEvidenceRefs,
                    rankContext);

                provenanceKind = ProvenanceKind.DeterministicInference;
                simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
            }
            else
            {
                string userPrompt = SecurityEvidencePathExplanationBuilder.BuildLlmUserPrompt(
                    path,
                    hops,
                    cutPoints,
                    explanationTemplate,
                    allowedEvidenceRefs,
                    rankContext);

                PromptRedactionOutcome redactedPrompt = promptRedactor.Redact(userPrompt);

                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    // A stored crown-jewel assertion identifies a material path without trusting model output.
                    TimeSpan timeout = _verificationBudget.Reserve(
                        ExplanationSystemPrompt, redactedPrompt.Text, material,
                        maxInputTokens: material ? 16_384 : 8_192, outputTokens: PathExplanationMaxOutputTokens);
                    Task<string> CompleteAsync(CancellationToken token) => llm.CompleteJsonAsync(
                        ExplanationSystemPrompt, redactedPrompt.Text,
                        maxTokens: PathExplanationMaxOutputTokens, cancellationToken: token);

                    (string Response, IIndependentProviderQualitySample? Sample) observed =
                        await SemanticVerificationBudget.RunWithDeadlineAsync<(string, IIndependentProviderQualitySample?)>(
                        timeout, timeProvider ?? TimeProvider.System,
                        async token => qualityObserver is null
                            ? (await CompleteAsync(token).ConfigureAwait(false), (IIndependentProviderQualitySample?)null)
                            : await qualityObserver.ObserveAsync(CompleteAsync, token).ConfigureAwait(false),
                        cancellationToken);
                    string llmJson = observed.Response;
                    qualitySample = observed.Sample;
                    if (qualitySample?.IsSyntheticRecovery == true)
                    {
                        content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                            path, hops, cutPoints, allowedEvidenceRefs, rankContext);
                        provenanceKind = ProvenanceKind.DeterministicInference;
                        simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
                        modelOutputRejection =
                            "A synthetic provider recovery check ran instead of model path analysis. Showing the stored-path summary.";
                    }
                    else if (!SecurityEvidencePathExplanationBuilder.TryParseLlmResponse(
                            llmJson,
                            allowedEvidenceRefs,
                            allowedArmIds,
                            out content,
                            out string? rejectionReason))
                    {
                        content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                            path,
                            hops,
                            cutPoints,
                            allowedEvidenceRefs,
                            rankContext);
                        provenanceKind = ProvenanceKind.DeterministicInference;
                        simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
                        modelOutputRejection =
                            (usesStoredReachability ? null : rejectionReason)
                            ?? "Model output was rejected; showing the stored-path summary.";
                    }
                    else
                    {
                        provenanceKind = ProvenanceKind.AiInference;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    string? budgetReason = ex switch
                    {
                        SemanticVerificationDeferredException deferred => deferred.Message,
                        LlmTokenQuotaExceededException => "The tenant AI spending or token allowance denied verification.",
                        CostLimitExceededException => "The run AI spending or token allowance was exhausted.",
                        _ => null,
                    };
                    if (budgetReason is null)
                    {
                        logger.LogWarning(
                            ex,
                            "Model path explanation failed; using stored-path summary for PathId={PathId}.",
                            pathId);
                    }
                    content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                        path,
                        hops,
                        cutPoints,
                        allowedEvidenceRefs,
                        rankContext);
                    provenanceKind = ProvenanceKind.DeterministicInference;
                    simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
                    modelOutputRejection = budgetReason is null
                        ? "Model completion failed; showing the stored-path summary."
                        : $"{budgetReason} The model claim remains unverified. Showing the stored-path summary.";
                    if (budgetReason is not null && material)
                        modelOutputRejection += $" {SemanticVerificationBudget.HumanReviewGuidance}";
                }
            }

            string? configurationFact = null;
            InventoryFalsificationProbe? inventoryFalsification = null;
            if (provenanceKind == ProvenanceKind.AiInference &&
                (content.StorageSharedKeyAccessDisabledHopOrdinal.HasValue || MentionsSetting(content, InventoryStorageSharedKeyVerifier.MentionsSetting)))
            {
                Guid? resourceId = content.PublicNetworkAccessDisabledHopOrdinal.HasValue || MentionsPublicNetworkAccess(content)
                    || content.StorageMinimumTls12HopOrdinal.HasValue
                    || MentionsSetting(content, InventoryStorageMinimumTlsVerifier.MentionsMinimumTls)
                    ? null : ResolveCitedResource(scope, path, hops, content, content.StorageSharedKeyAccessDisabledHopOrdinal);
                StorageSharedKeyVerification? observation = snapshotRepository is not null && resourceId is Guid id
                    ? await InventoryStorageSharedKeyVerifier.VerifyAsync(
                        snapshotRepository, scope, path.SnapshotId, id, timeProvider ?? TimeProvider.System, cancellationToken)
                    : null;

                inventoryFalsification = StorageInventoryCounterexample.EvaluateSharedKey(resourceId, observation);

                content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                    path, hops, cutPoints, allowedEvidenceRefs, rankContext);
                provenanceKind = ProvenanceKind.DeterministicInference;
                simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
                if (inventoryFalsification.Outcome == InventoryFalsificationOutcome.SurvivedWithinTestedScope &&
                    observation is { ResourceRowId: Guid row, CapturedUtc: DateTime captured })
                {
                    configurationFact = $" Azure Storage {resourceId:D} records allowSharedKeyAccess=false in "
                        + $"snapshot {path.SnapshotId:D}, resource row {row:D}, captured {captured:O} "
                        + $"({StorageSharedKeyVerification.CurrentVerifierVersion}). Live authentication was not tested.";
                }
                else
                {
                    modelOutputRejection = inventoryFalsification.Outcome switch
                    {
                        InventoryFalsificationOutcome.Refuted => "Refuted by the scoped Azure inventory. Shared Key access is explicitly enabled.",
                        InventoryFalsificationOutcome.HumanReviewRequired =>
                            "Human review required. A cited resource is required to verify Shared Key access.",
                        _ => "Untestable. An explicit, fresh, cited Azure Storage setting is required to verify Shared Key access.",
                    };
                }
            }
            else if (provenanceKind == ProvenanceKind.AiInference &&
                (content.StorageMinimumTls12HopOrdinal.HasValue ||
                 MentionsSetting(content, InventoryStorageMinimumTlsVerifier.MentionsMinimumTls)))
            {
                Guid? resourceId = content.PublicNetworkAccessDisabledHopOrdinal.HasValue || MentionsPublicNetworkAccess(content)
                    ? null : ResolveCitedResource(scope, path, hops, content, content.StorageMinimumTls12HopOrdinal);
                StorageMinimumTlsVerification? tls = snapshotRepository is not null && resourceId is Guid id
                    ? await InventoryStorageMinimumTlsVerifier.VerifyAsync(
                        snapshotRepository, scope, path.SnapshotId, id, timeProvider ?? TimeProvider.System, cancellationToken)
                    : null;
                inventoryFalsification = StorageInventoryCounterexample.EvaluateMinimumTls(resourceId, tls);
                content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                    path, hops, cutPoints, allowedEvidenceRefs, rankContext);
                provenanceKind = ProvenanceKind.DeterministicInference;
                simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;
                if (inventoryFalsification.Outcome == InventoryFalsificationOutcome.SurvivedWithinTestedScope &&
                    inventoryFalsification.StorageMinimumTls is { SnapshotId: Guid verifiedSnapshot,
                        CapturedUtc: DateTime capturedUtc, ResourceRowId: Guid verifiedRow } proof)
                {
                    configurationFact = $" Azure Storage {proof.CloudResourceId:D} has configured minimum TLS 1.2 in "
                        + $"snapshot {verifiedSnapshot:D}, resource row {verifiedRow:D}, captured {capturedUtc:O} "
                        + $"({StorageMinimumTlsVerification.VerifierVersion}). Live protocol enforcement was not tested.";
                }
                else
                {
                    modelOutputRejection = inventoryFalsification.Outcome switch
                    {
                        InventoryFalsificationOutcome.Refuted =>
                            "The scoped Azure inventory contradicts the proposed minimum TLS 1.2 setting.",
                        InventoryFalsificationOutcome.HumanReviewRequired =>
                            "Human review required. The proposed minimum TLS setting remains unverified without one cited Azure Storage resource.",
                        _ => "The proposed minimum TLS setting remains unverified. A scoped, fresh, cited Azure Storage observation is required.",
                    };
                }
            }
            else if (provenanceKind == ProvenanceKind.AiInference &&
                (content.PublicNetworkAccessDisabledHopOrdinal.HasValue || MentionsPublicNetworkAccess(content)))
            {
                Guid? resourceId = ResolveCitedResource(scope, path, hops, content, content.PublicNetworkAccessDisabledHopOrdinal);
                PublicNetworkAccessVerification? verification = snapshotRepository is not null && resourceId is Guid id
                    ? await InventoryPublicNetworkAccessVerifier.VerifyAsync(
                        snapshotRepository, scope, path.SnapshotId, id, timeProvider ?? TimeProvider.System, cancellationToken)
                    : null;
                content = SecurityEvidencePathExplanationBuilder.BuildSimulatorExplanation(
                    path, hops, cutPoints, allowedEvidenceRefs, rankContext);
                provenanceKind = ProvenanceKind.DeterministicInference;
                simulatorLabel = SecurityEvidencePathExplanationBuilder.SimulatorLabel;

                string? provenance = InventoryPublicNetworkAccessProvenance.Format(scope, verification);
                InventoryFalsificationProbe probe = PublicNetworkAccessCounterexample.Evaluate(
                    provenance is null ? null : verification, hasResourceBinding: resourceId is not null);
                inventoryFalsification = probe;
                switch (probe.Outcome)
                {
                    case InventoryFalsificationOutcome.SurvivedWithinTestedScope:
                        claimOutcome = IndependentProviderClaimOutcome.Supported;
                        configurationFact = " " + provenance
                            + " The hypothesis survived within the tested scope.";
                        break;
                    case InventoryFalsificationOutcome.Refuted:
                        claimOutcome = IndependentProviderClaimOutcome.Contradicted;
                        modelOutputRejection = "Refuted by the scoped Azure inventory. The public network access claim was contradicted. "
                            + probe.Coverage;
                        break;
                    case InventoryFalsificationOutcome.HumanReviewRequired:
                        modelOutputRejection = "Human review required. The public network access claim remains unverified without a cited resource.";
                        break;
                    default:
                        modelOutputRejection = "Untestable. The public network access claim remains unverified in the path inventory snapshot. "
                            + probe.Coverage;
                        break;
                }
            }

            if (string.IsNullOrWhiteSpace(content.ExecutiveSummary))
            {
                return new SecurityEvidencePathExplanationResult
                {
                    Succeeded = false,
                    ErrorMessage = "Path explanation generation returned empty text.",
                };
            }

            IReadOnlyList<string> validCitations;
            string summary;
            if (usesStoredReachability)
            {
                // Free-text hypotheses and advice could reintroduce the same claim outside the verdict.
                // Render from the stored path, then append only independently verified configuration facts.
                SecurityEvidencePathHopRecord[] citedHops = hops
                    .Where(hop => IntendedReachabilityPathNarrative.IsBoundInventoryHop(path, hop))
                    .ToArray();
                validCitations = SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(pathId, citedHops, cutPoints);
                summary = IntendedReachabilityPathNarrative.BuildExecutiveSummary(path, citedHops, citedHops.Length != hops.Count);
                provenanceKind = ProvenanceKind.DeterministicInference;
            }
            else
            {
                validCitations = SecurityEvidencePathExplanationValidator.FilterCitedEvidenceRefs(
                    content.CitedEvidenceRefs, allowedEvidenceRefs);
                summary = provenanceKind == ProvenanceKind.AiInference
                    ? "Model commentary (not independently verified): " + content.ExecutiveSummary
                    : content.ExecutiveSummary;
            }

            if (configurationFact is not null)
                summary += " Independently verified configuration: " + configurationFact.TrimStart();

            DateTime createdUtc = (timeProvider ?? TimeProvider.System).UtcNowDateTime();
            Guid explanationId = Guid.NewGuid();

            SecurityEvidencePathExplanationRecord record = new()
            {
                ExplanationId = explanationId,
                PathId = pathId,
                TenantId = scope.TenantId,
                ExecutiveSummary = summary,
                BusinessImpactHypotheses = usesStoredReachability ? [] : content.BusinessImpactHypotheses,
                ProposedRemediation = usesStoredReachability
                    ? SecurityEvidencePathExplanationBuilder.BuildProposedRemediation(path, hops, cutPoints)
                    : content.ProposedRemediation,
                CitedEvidenceRefs = validCitations,
                ProvenanceKind = provenanceKind,
                SimulatorLabel = simulatorLabel,
                ModelOutputRejection = modelOutputRejection,
                InventoryFalsification = inventoryFalsification,
                CreatedUtc = createdUtc,
            };

            await explanationRepository.InsertAsync(record, cancellationToken);

            if (verificationAudit is not null && record.InventoryFalsification is { } storedProbe &&
                InventoryVerificationProvenanceProjection.FromProbe(scope, VerificationSubjectKind.SecurityEvidencePath,
                    path.PathId.ToString("D"), path.SnapshotId, path.SnapshotId, storedProbe, createdUtc) is { } auditedProvenance)
            {
                const string eventType = AuditEventTypes.SecurityEvidencePathVerificationRecorded;
                var audit = new AuditEvent
                {
                    EventType = eventType,
                    OccurredUtc = createdUtc,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    ArtifactId = explanationId,
                    DataJson = JsonSerializer.Serialize(new { path.PathId, explanationId, verificationProvenance = auditedProvenance },
                        InventoryVerificationProvenanceProjection.JsonOptions),
                };
                await DurableAuditLogRetry.TryLogAsync(ct => verificationAudit.LogAsync(audit, ct), logger, eventType,
                    cancellationToken, auditEventTypeForMetrics: eventType);
            }

            if (qualitySample is not null)
            {
                try
                {
                    await qualitySample.RecordAsync(scope, explanationId, claimOutcome, material,
                        record.InventoryFalsification, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Independent provider quality observation could not be recorded for PathId={PathId}.", pathId);
                }
            }

            return new SecurityEvidencePathExplanationResult
            {
                Succeeded = true,
                Explanation = record,
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ConflictException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Path explanation generation failed for PathId={PathId}.", pathId);

            return new SecurityEvidencePathExplanationResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    private static Guid? ResolveCitedResource(
        ScopeContext scope, SecurityEvidencePathRecord path, IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        SecurityEvidencePathExplanationContent content, int? ordinal)
    {
        if (ordinal is not > 0)
            return null;

        SecurityEvidencePathHopRecord[] matches = hops.Where(hop => hop.HopOrdinal == ordinal).Take(2).ToArray();
        if (matches.Length != 1 || matches[0].PathId != path.PathId || matches[0].TenantId != scope.TenantId ||
            matches[0].CloudResourceId is not Guid resourceId || resourceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(matches[0].EvidenceReference) ||
            !content.CitedEvidenceRefs.Contains(matches[0].EvidenceReference.Trim(), StringComparer.OrdinalIgnoreCase))
            return null;

        return resourceId;
    }

    private static bool MentionsPublicNetworkAccess(SecurityEvidencePathExplanationContent content) =>
        MentionsSetting(content, text =>
            text is not null && (text.Contains("publicNetworkAccess", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("public network access", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("public-network-access", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("public_network_access", StringComparison.OrdinalIgnoreCase)));

    private static bool MentionsSetting(SecurityEvidencePathExplanationContent content, Func<string?, bool> mentions) =>
        mentions(content.ExecutiveSummary) ||
        content.BusinessImpactHypotheses.Any(mentions) ||
        mentions(content.ProposedRemediation.RecommendedChange) ||
        mentions(content.ProposedRemediation.RecommendedChangeSource) ||
        mentions(content.ProposedRemediation.SuggestedPatternKey) ||
        content.ProposedRemediation.VerificationQueries.Any(mentions) ||
        content.ProposedRemediation.Preconditions.Any(mentions);

    private static async Task<string> BuildRankContextAsync(
        ScopeContext scope,
        SecurityEvidencePathRecord selectedPath,
        ISecurityEvidencePathRankRepository? rankRepository,
        CancellationToken cancellationToken)
    {
        if (rankRepository is null)
        {
            return SecurityEvidencePathRankContextBuilder.NoNextStoredPathSentence;
        }

        IReadOnlyList<SecurityEvidencePathRankRecord> ranks =
            await rankRepository.ListBySnapshotAsync(
                ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), selectedPath.SnapshotId),
                cancellationToken);

        return SecurityEvidencePathRankContextBuilder.BuildNextStoredPathRankContext(selectedPath.PathId, ranks);
    }
}
