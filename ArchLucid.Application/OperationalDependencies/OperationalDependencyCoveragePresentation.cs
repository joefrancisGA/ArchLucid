using System.Net;
using System.Text;

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

internal static class OperationalDependencyCoveragePresentation
{
    private const int DiagramEdgeLimit = 30;

    internal static string Diagram(OperationalDependencyCoverageAssessment assessment)
    {
        StringBuilder output = new("flowchart TD\n");
        Dictionary<string, string> aliases = new(StringComparer.Ordinal);
        string root = Node(assessment.ServiceId, assessment.ServiceLabel);
        int i = 0;
        foreach (var coverage in assessment.Classes)
            output.AppendLine($"    {root} -. coverage .-> c{i++}[\"{coverage.DependencyClass}: {coverage.Status}\"]");
        foreach (var edge in assessment.Relationships.Take(DiagramEdgeLimit))
        {
            string from = Node(edge.DependentId, edge.DependentLabel);
            string to = Node(edge.DependencyId, edge.DependencyLabel);
            output.AppendLine($"    {from} -->|{edge.DependencyClass} {edge.Status}| {to}");
        }

        if (assessment.Relationships.Count > DiagramEdgeLimit || assessment.RelationshipsTruncated)
            output.AppendLine($"    {root} -.-> limit[\"Only the first {DiagramEdgeLimit} relationships are shown\"]");
        return output.ToString();

        string Node(string id, string label)
        {
            if (aliases.TryGetValue(id, out string? alias))
                return alias;
            alias = $"n{aliases.Count}";
            aliases.Add(id, alias);
            string safe = new(label.Take(72).Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' ? c : ' ').ToArray());
            output.AppendLine($"    {alias}[\"{safe.Trim()}\"]");
            return alias;
        }
    }

    internal static string Report(OperationalDependencyCoverageAssessment assessment, bool targetsTruncated = false,
        OperationalDependencyDiscovery? discovery = null)
    {
        OperationalDependencyCoverageCompletenessHonesty.Assessment honesty =
            OperationalDependencyCoverageCompletenessHonesty.Classify(assessment, targetsTruncated, discovery);
        StringBuilder text = new();
        text.AppendLine("# Operational dependency coverage");
        text.AppendLine();
        text.AppendLine($"Service: {Safe(assessment.ServiceLabel)} ({Safe(assessment.ServiceId)})");
        text.AppendLine($"Requested environment: {Safe(assessment.Environment)}");
        text.AppendLine($"Observation window: {assessment.FromUtc:O} to {assessment.ToUtc:O}");
        text.AppendLine();
        text.AppendLine("Recorded relationships and coverage are separate. An unobserved dependency is not absent.");
        text.AppendLine();
        text.AppendLine("## Interpretation limits");
        text.AppendLine();
        // Prose covers the always-true global limit; skip reprinting that same machine code below.
        text.AppendLine("- Global dependency completeness: not supported for any result in this view.");
        text.AppendLine(honesty.MayInferServiceEnvironmentCompleteness
            ? "- Service-environment completeness: established only for the scoped dependency classes and interval in this request."
            : "- Service-environment completeness: not established. Recorded relationships and scoped-absence receipts do not imply full coverage.");
        foreach (string code in honesty.LimitationCodes)
        {
            if (code == OperationalDependencyCoverageLimitationCodes.GlobalDependencyCompletenessNotSupported)
                continue;

            text.AppendLine($"- Limitation: {code}");
        }

        text.AppendLine();
        text.AppendLine("## Evidence sources");
        text.AppendLine();
        foreach (var source in assessment.Sources)
            text.AppendLine($"- {source.Source} / {source.SnapshotId:D} / {Safe(source.Version)} / {source.RecordedUtc:O}");

        text.AppendLine();
        text.AppendLine("## Coverage by dependency class");
        text.AppendLine();
        foreach (var coverage in assessment.Classes)
        {
            text.AppendLine($"- **{coverage.DependencyClass}: {coverage.Status}.** Scoped absence: {(coverage.CanAssertScopedAbsence ? "recorded" : "not established")}.");
            foreach (string reason in coverage.Reasons)
                text.AppendLine($"  - {reason}");
            foreach (var check in coverage.Checks)
                text.AppendLine($"  - Check {check.SnapshotId:D} / {Safe(check.RecordId)} ({check.Provenance})");
            text.AppendLine($"  - Read-only verification: {coverage.ReadOnlyVerification}");
        }

        text.AppendLine();
        text.AppendLine("## Recorded relationships");
        text.AppendLine();
        foreach (var edge in assessment.Relationships)
        {
            text.AppendLine($"- {Safe(edge.DependentLabel)} → {Safe(edge.DependencyLabel)} / {edge.DependencyClass} / {edge.Status} ({edge.Reason})");
            text.AppendLine($"  - Evidence: {edge.Evidence.SnapshotId:D} / {Safe(edge.Evidence.RecordId)} / {Safe(edge.Evidence.NativeRelationship)} / {Safe(edge.Evidence.Provenance)} / {Safe(edge.Evidence.SourceRule)}");
        }

        if (assessment.Relationships.Count == 0)
            text.AppendLine("No relationships were recorded in this view. See coverage limits before interpreting the result.");
        if (assessment.RelationshipsTruncated)
            text.AppendLine("Relationship output is truncated. This is not a complete relationship listing.");
        return text.ToString();
    }

    private static string Safe(string? value) => string.IsNullOrEmpty(value) ? "not recorded" : string.Concat(
        WebUtility.HtmlEncode(string.Concat(value.Select(c => char.IsControl(c) ? ' ' : c)))
            .Select(c => c is '[' or ']' or '(' or ')' or '*' or '_' or '`' or '\\' ? "\\" + c : c.ToString()));
}
