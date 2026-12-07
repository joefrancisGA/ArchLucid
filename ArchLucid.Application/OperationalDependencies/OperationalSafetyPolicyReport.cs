using System.Text;
using System.Text.Json;

namespace ArchLucid.Application.OperationalDependencies;

internal static class OperationalSafetyPolicyReport
{
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web);

    public static string Appendix(PinnedOperationalSafetyPolicy pinned, OperationalContinuityResult preview)
    {
        StringBuilder report = new("\n## Governed operational safety policy\n\n");
        report.AppendLine("Advisory only. The signed observation objective above is not a tenant policy or execution authorization.");
        report.AppendLine("Unset limits and unsupported planning facts are not inferred from inventory or the observation window.");
        report.AppendLine($"Effective policy pin: `{pinned.Pin}` (schema {pinned.SchemaVersion}).");
        foreach (var source in pinned.Sources)
            report.AppendLine($"- Policy source: {source}");

        for (int i = 0; i < preview.Scenarios.Count; i++)
        {
            var result = OperationalSafetyPolicyEvaluator.Evaluate(pinned, preview.Context, preview.Scenarios[i],
                preview.ModeledScopeComplete, preview.PlanningFacts);
            report.AppendLine($"\n### Scenario {i + 1} — {Label(result.Verdict)}");
            foreach (var rule in result.Rules)
            {
                string kind = rule.HardConstraint ? "constraint" : "preference";
                report.AppendLine($"- {rule.Rule} ({kind}): {rule.State}. {rule.Reason}.");
            }
        }

        report.AppendLine("\n<details><summary>Pinned policy values for replay</summary>\n");
        report.AppendLine("```json");
        report.AppendLine(JsonSerializer.Serialize(pinned, SnapshotJson));
        report.AppendLine("```");
        report.AppendLine("\n</details>");
        return report.ToString();
    }

    private static string Label(OperationalSafetyVerdict verdict) => verdict switch
    {
        OperationalSafetyVerdict.Infeasible => "infeasible under pinned policy",
        OperationalSafetyVerdict.WithinModeledConstraints => "within modeled constraints",
        _ => "insufficient evidence",
    };
}
