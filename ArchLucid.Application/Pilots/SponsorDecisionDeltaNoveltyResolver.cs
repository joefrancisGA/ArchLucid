using System.Globalization;
using System.Text;

using ArchLucid.Application.Reporting;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Pilots;

using ArchLucid.Core.Text;

namespace ArchLucid.Application.Pilots;

/// <summary>
///     Derives sponsor-safe decision-delta and novelty-confidence posture from persisted run findings and proof gates.
/// </summary>
public static class SponsorDecisionDeltaNoveltyResolver
{
    public const string DecisionDeltaSectionHeading = "## Decision delta (recommended changes)";
    public const string NoveltyConfidenceSectionHeading = "## Novelty confidence";

    public static SponsorDecisionDeltaNoveltyResult Resolve(
        ArchitectureRunDetail detail,
        PilotRunDeltas deltas,
        ProofPackageCompletenessResponse proof,
        PilotBuyerSafeEvidenceGateResult buyerSafeGate)
    {
        ArgumentNullException.ThrowIfNull(detail);
        ArgumentNullException.ThrowIfNull(deltas);
        ArgumentNullException.ThrowIfNull(proof);
        ArgumentNullException.ThrowIfNull(buyerSafeGate);

        List<ArchitectureFinding> materialFindings = CollectMaterialFindings(detail, deltas);
        int materialFindingTotal = PilotSponsorMaterialFindingsResolver.Resolve(detail, deltas).Count;
        string decisionDeltaSummary = BuildDecisionDeltaSummary(materialFindings, materialFindingTotal, detail.IsCommitted);
        string nonObviousRationale = BuildNonObviousRationale(materialFindings, deltas, proof);
        SponsorNoveltyConfidence noveltyConfidence = ResolveNoveltyConfidence(materialFindings, deltas, proof, buyerSafeGate);
        string evidenceClassLabel = ResolveEvidenceClassLabel(proof, buyerSafeGate, deltas);
        string confidenceBasisSummary = BuildConfidenceBasisSummary(materialFindings, proof, buyerSafeGate, deltas);

        return new SponsorDecisionDeltaNoveltyResult(
            decisionDeltaSummary,
            nonObviousRationale,
            noveltyConfidence,
            evidenceClassLabel,
            confidenceBasisSummary);
    }

    private static List<ArchitectureFinding> CollectMaterialFindings(ArchitectureRunDetail detail, PilotRunDeltas deltas)
    {
        return PilotSponsorMaterialFindingsResolver.Resolve(detail, deltas)
            .OrderByDescending(static finding => finding.Severity)
            .ThenBy(static finding => finding.Category, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();
    }

    private static string BuildDecisionDeltaSummary(
        IReadOnlyList<ArchitectureFinding> findings,
        int materialFindingTotal,
        bool isCommitted)
    {
        if (!isCommitted)
        {
            return "Review package is not committed — no sponsor-safe decision delta is attested yet. Finalize the review package before forwarding.";
        }

        if (findings.Count == 0)
        {
            return PilotSponsorMaterialFindingsHonestyCopy.MaterialFindingsSetStoredEmpty;
        }

        StringBuilder sb = new();

        for (int index = 0; index < findings.Count; index++)
        {
            ArchitectureFinding finding = findings[index];
            string severity = finding.Severity.ToString();
            string category = string.IsNullOrWhiteSpace(finding.Category) ? "Category was not stored." : finding.Category.Trim();
            string message = Truncate(finding.Message, 180);
            string categoryDisplay = FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(category);
            string messageDisplay = FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(message);

            sb.Append(CultureInfo.InvariantCulture, $"{index + 1}. **{severity}** ({categoryDisplay}) — {messageDisplay}");

            if (index < findings.Count - 1)
            {
                sb.Append("<br />");
            }
        }

        if (materialFindingTotal > findings.Count)
        {
            sb.Append("<br />");
            sb.Append(PilotSponsorMaterialFindingsHonestyCopy.MaterialFindingsRemainderSuffix);
            sb.Append(CultureInfo.InvariantCulture, $" ({findings.Count} listed; {materialFindingTotal} material findings stored.)");
        }

        return sb.ToString();
    }

    private static string BuildNonObviousRationale(
        IReadOnlyList<ArchitectureFinding> findings,
        PilotRunDeltas deltas,
        ProofPackageCompletenessResponse proof)
    {
        if (PilotDemoTenantDisciplineHonestyCopy.RequiresDemoDisciplineWarning(deltas))
        {
            return "Demo-derived output — treat as illustrative only; novelty is not attested for buyer outcomes.";
        }

        if (findings.Count == 0)
        {
            return "No findings to compare against a typical architecture review — non-obvious value is **not established** from this run alone.";
        }

        int evidenceBackedCount = findings.Count(static finding => finding.EvidenceRefs.Count > 0);
        bool hasHighSeverity = findings.Any(static finding =>
            finding.Severity is FindingSeverity.Error or FindingSeverity.Critical);

        if (hasHighSeverity && evidenceBackedCount >= 2)
        {
            return "Multiple severity-ranked findings include evidence references — the recommended changes are anchored to persisted proof, not generic checklist text.";
        }

        if (deltas.TopFindingEvidenceChain is not null)
        {
            return "Top-severity finding includes an evidence-chain pointer (manifest version + snapshot ids) — reviewers can trace why the recommendation differs from an undocumented baseline.";
        }

        return "Findings are present but evidence depth is limited — treat recommendations as directional until blind principal-architect validation is recorded.";
    }

    private static SponsorNoveltyConfidence ResolveNoveltyConfidence(
        IReadOnlyList<ArchitectureFinding> findings,
        PilotRunDeltas deltas,
        ProofPackageCompletenessResponse proof,
        PilotBuyerSafeEvidenceGateResult buyerSafeGate)
    {
        if (PilotDemoTenantDisciplineHonestyCopy.RequiresDemoDisciplineWarning(deltas))
            return SponsorNoveltyConfidence.NotAssessed;

        if (!IsBuyerSafeSendAllowed(buyerSafeGate) || PilotStrictPostureBlocksSponsorGradeClaims(deltas))
            return SponsorNoveltyConfidence.Low;

        if (findings.Count == 0)
            return SponsorNoveltyConfidence.NotAssessed;

        int scoredFindings = findings.Count(static finding =>
            finding.EvaluationConfidenceScore is >= 70
            || finding.ConfidenceLevel is FindingConfidenceLevel.High);

        if (scoredFindings >= 2
            && deltas.TopFindingEvidenceChain is not null
            && IsLlmBasisResolved(deltas, proof)
            && IsAuditBasisResolved(deltas, proof))
            return SponsorNoveltyConfidence.Strong;

        if (findings.Any(static finding => finding.EvidenceRefs.Count > 0))
            return SponsorNoveltyConfidence.Partial;

        return SponsorNoveltyConfidence.Low;
    }

    private static string ResolveEvidenceClassLabel(
        ProofPackageCompletenessResponse proof,
        PilotBuyerSafeEvidenceGateResult buyerSafeGate,
        PilotRunDeltas deltas)
    {
        if (PilotDemoTenantDisciplineHonestyCopy.RequiresDemoDisciplineWarning(deltas))
            return "Demo-derived (not buyer outcome evidence)";

        if (!IsBuyerSafeSendAllowed(buyerSafeGate))
            return "Internal review only — buyer-safe send gate failed";

        // Prefer the more conservative of live deltas vs proof DTO so a stale true flag cannot overclaim.
        if (!IsLlmBasisResolved(deltas, proof))
            return "Persisted run proof — LLM call basis unresolved";

        if (!IsAuditBasisResolved(deltas, proof))
            return "Persisted run proof — audit row basis unresolved";

        if (PilotStrictPostureSatisfied(deltas))
            return "Persisted run proof with PilotStrict posture attested";

        return "Persisted run proof — PilotStrict posture incomplete";
    }

    private static string BuildConfidenceBasisSummary(
        IReadOnlyList<ArchitectureFinding> findings,
        ProofPackageCompletenessResponse proof,
        PilotBuyerSafeEvidenceGateResult buyerSafeGate,
        PilotRunDeltas deltas)
    {
        List<string> parts =
        [
            $"active findings: {findings.Count.ToString(CultureInfo.InvariantCulture)}",
            $"PilotStrict posture: {(PilotStrictPostureSatisfied(deltas) ? "satisfied" : "failed")}",
            $"buyer-safe send gate: {(IsBuyerSafeSendAllowed(buyerSafeGate) ? "allowed" : "blocked")}",
            $"LLM trace rows resolved: {(IsLlmBasisResolved(deltas, proof) ? deltas.LlmCallCount.ToString(CultureInfo.InvariantCulture) : "no")}",
            $"audit row count resolved: {(IsAuditBasisResolved(deltas, proof) ? "yes" : "no")}",
            "blind principal-architect sessions: not inferred — see repository `docs/go-to-market/Architect_Evaluation/PRINCIPAL_ARCHITECT_INSIGHT_VALIDATION_PROTOCOL.md`",
        ];

        return string.Join("; ", parts) + ".";
    }

    private static bool IsLlmBasisResolved(PilotRunDeltas deltas, ProofPackageCompletenessResponse proof) =>
        deltas.LlmCallCountResolved && proof.LlmCallCountResolved;

    private static bool IsAuditBasisResolved(PilotRunDeltas deltas, ProofPackageCompletenessResponse proof) =>
        deltas.AuditRowCountResolved && proof.AuditRowCountResolved;

    private static bool IsBuyerSafeSendAllowed(PilotBuyerSafeEvidenceGateResult buyerSafeGate) =>
        buyerSafeGate.ProofSendability is ProofPackageSendability.Sendable
        or ProofPackageSendability.SendableWithCaveats;

    private static bool PilotStrictPostureBlocksSponsorGradeClaims(PilotRunDeltas deltas) =>
        !deltas.AgentOutputPilotStrictSignalsResolved || deltas.AgentOutputPilotStrictViolatesSponsorEvidence;

    private static bool PilotStrictPostureSatisfied(PilotRunDeltas deltas) =>
        deltas.AgentOutputPilotStrictSignalsResolved && !deltas.AgentOutputPilotStrictViolatesSponsorEvidence;

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return ArchitectureRunFindingsCsvFormatter.FindingMessageNotStoredLabel;

        string trimmed = value.Trim();

        if (trimmed.Length <= maxLength)
            return trimmed;

        return UnicodeTextBoundary.DisplayPrefix(trimmed, maxLength - 1) + "…";
    }
}
