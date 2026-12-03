using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Merge;
using ArchLucid.KnowledgeGraph.Models;

using ExplainabilityMarkers = ArchLucid.Decisioning.Findings.ExplainabilityTraceMarkers;

using ArchLucid.Core.Text;

namespace ArchLucid.Decisioning.Findings.Factories;

public static class FindingFactory
{
    public static Finding CreateRequirementFinding(
        string engineType,
        string title,
        string rationale,
        string requirementName,
        string? requirementText,
        bool isMandatory,
        IEnumerable<string>? relatedNodeIds = null)
        => RequirementFindingFactory.CreateRequirementFinding(
            engineType,
            title,
            rationale,
            requirementName,
            requirementText,
            isMandatory,
            relatedNodeIds);

    public static Finding CreateTopologyGapFinding(
        string engineType,
        string title,
        string rationale,
        string gapCode,
        string description,
        string impact,
        FindingSeverity severity = FindingSeverity.Warning,
        IEnumerable<string>? relatedNodeIds = null)
        => TopologyFindingFactory.CreateTopologyGapFinding(
            engineType,
            title,
            rationale,
            gapCode,
            description,
            impact,
            severity,
            relatedNodeIds);

    public static Finding CreateRequirementGapFinding(
        string engineType,
        string title,
        string rationale,
        string gapCode,
        string description,
        string impact,
        FindingSeverity severity = FindingSeverity.Warning,
        IEnumerable<string>? relatedNodeIds = null)
        => RequirementFindingFactory.CreateRequirementGapFinding(
            engineType,
            title,
            rationale,
            gapCode,
            description,
            impact,
            severity,
            relatedNodeIds);

    public static Finding CreateSecurityGapFinding(
        string engineType,
        string title,
        string rationale,
        string gapCode,
        string description,
        string impact,
        FindingSeverity severity = FindingSeverity.Warning,
        IEnumerable<string>? relatedNodeIds = null)
        => TopologyFindingFactory.CreateSecurityGapFinding(
            engineType,
            title,
            rationale,
            gapCode,
            description,
            impact,
            severity,
            relatedNodeIds);

    public static Finding CreatePolicyApplicabilityFinding(
        string engineType,
        GraphNode policyNode,
        string? policyReference,
        IReadOnlyList<string> applicableTopologyNodeIds,
        IReadOnlyList<string> graphNodeIdsExamined)
        => PolicyApplicabilityFindingFactory.CreatePolicyApplicabilityFinding(
            engineType,
            policyNode,
            policyReference,
            applicableTopologyNodeIds,
            graphNodeIdsExamined);

    public static Finding CreatePolicyApplicabilityGapFinding(
        string engineType,
        GraphNode policyNode,
        string? policyReference,
        string gapRationale)
        => PolicyApplicabilityFindingFactory.CreatePolicyApplicabilityGapFinding(
            engineType,
            policyNode,
            policyReference,
            gapRationale);

    /// <summary>
    ///     Maps an LLM <see cref="ArchitectureFinding" /> plus agent/execution metadata into a persisted-shaped
    ///     <see cref="Finding" />.
    /// </summary>
    public static Finding CreateFromAgentArchitectureFinding(
        ArchitectureFinding finding,
        AgentResult agentResult,
        AgentExecutionTrace? trace = null)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(agentResult);

        string? traceKey = trace?.TraceId;
        string? agentExecutionTraceId = null;

        if (!string.IsNullOrWhiteSpace(traceKey))
        {
            string trimmedTrace = traceKey.Trim();
            agentExecutionTraceId = trimmedTrace.Length > 32 ? trimmedTrace[..32] : trimmedTrace;
        }

        List<string> notes = finding.EvidenceRefs.ConvertAll(static r => $"evidence:{r}");
        List<string> citations = finding.EvidenceRefs
            .Where(static r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        bool verified = AgentArchitectureFindingEmissionGate.HasIndependentAuthority(finding, agentResult.RunId);
        (string? reasoningTrace, string? reasoningDigest) = ReasoningTraceBounds.Normalize(verified ? null : agentResult.ReasoningTrace);
        string agentRuleId = $"agent-{agentResult.AgentType}";
        string decisionSummary = $"Recorded architecture finding from {agentResult.AgentType} agent.";
        string message = finding.Message?.Trim() ?? string.Empty;
        string title = message.Length == 0
            ? "Finding message title was not stored."
            : message.Length > 500
                ? UnicodeTextBoundary.ScalarPrefix(message, 500)
                : message;

        Dictionary<string, string> properties = [];
        if (verified)
            properties[AgentInventoryFindingReceipt.PropertyKey] = JsonSerializer.Serialize(finding.InventoryVerification);

        return new Finding
        {
            FindingSchemaVersion = FindingsSchema.CurrentFindingVersion,
            FindingId = finding.FindingId,
            Properties = properties,
            Payload = verified ? finding : null,
            PayloadType = verified ? nameof(ArchitectureFinding) : null,
            Classification = verified ? FindingClassification.DecisionGradeFinding : FindingClassification.ChecklistCoverage,
            Treatment = verified ? finding.Treatment : FindingTreatment.DemoteToChecklist,
            FindingType = $"AgentArchitectureFinding-{agentResult.AgentType}",
            Category = verified ? "Inventory configuration" :
                string.IsNullOrWhiteSpace(finding.Category) ? "Category was not stored." : finding.Category.Trim(),
            EngineType = agentResult.AgentType.ToString(),
            Severity = verified ? FindingSeverity.Info : finding.Severity,
            Title = title,
            Rationale = message.Length == 0 ? "Finding message title was not stored." : message,
            RelatedNodeIds = [],
            ConfidenceScore = finding.ConfidenceScore,
            EvaluationConfidenceScore = finding.EvaluationConfidenceScore,
            ConfidenceLevel = finding.ConfidenceLevel,
            EnforcementTier = FindingEnforcementTier.Advisory,
            AgentExecutionTraceId = agentExecutionTraceId,
            ModelDeploymentName = trace?.ModelDeploymentName,
            ModelAlias = trace?.ModelAlias,
            ModelVersion = trace?.ModelVersion,
            PromptTemplateId = trace?.PromptTemplateId,
            PromptTemplateVersion = trace?.PromptTemplateVersion,
            Trace = new ExplainabilityTrace
            {
                SourceAgentExecutionTraceId = traceKey,
                RulesApplied = [agentRuleId],
                DecisionsTaken = [decisionSummary],
                Notes = notes,
                Citations = citations,
                AlternativePathsConsidered = [ExplainabilityMarkers.RuleBasedDeterministicSinglePathNote],
                ReasoningTrace = reasoningTrace,
                ReasoningTraceDigestSha256 = reasoningDigest,
            },
        };
    }
}
