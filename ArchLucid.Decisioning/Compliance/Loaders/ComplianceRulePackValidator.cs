using ArchLucid.Decisioning.Compliance.Models;

namespace ArchLucid.Decisioning.Compliance.Loaders;

public class ComplianceRulePackValidator : IComplianceRulePackValidator
{
    public void Validate(ComplianceRulePack rulePack)
    {
        ArgumentNullException.ThrowIfNull(rulePack);

        if (string.IsNullOrWhiteSpace(rulePack.RulePackId))
            throw new InvalidOperationException("Compliance RulePackId is required.");

        if (string.IsNullOrWhiteSpace(rulePack.Version))
            throw new InvalidOperationException("Compliance rule pack version is required.");

        List<string> duplicateIds = rulePack.Rules
            .GroupBy(x => x.RuleId, StringComparer.OrdinalIgnoreCase)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToList();

        if (duplicateIds.Count > 0)
            throw new InvalidOperationException(
                $"Duplicate compliance rule IDs found: {string.Join(", ", duplicateIds)}");

        foreach (ComplianceRule rule in rulePack.Rules)
            ValidateRuleShape(rule);
    }

    /// <summary>
    ///     Validates JSON-backed rule documents before mapping so omitted fields are not coerced into defaults.
    /// </summary>
    internal static void ValidateRuleDocument(ComplianceRuleDocument rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        ValidateRequiredRuleFields(
            rule.RuleId,
            rule.ControlId,
            rule.ControlName,
            rule.AppliesToCategory,
            rule.RequiredNodeType,
            rule.RequiredEdgeType,
            rule.Severity,
            rule.Description);
    }

    private static void ValidateRuleShape(ComplianceRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        ValidateRequiredRuleFields(
            rule.RuleId,
            rule.ControlId,
            rule.ControlName,
            rule.AppliesToCategory,
            rule.RequiredNodeType,
            rule.RequiredEdgeType,
            rule.Severity,
            rule.Description);
    }

    private static void ValidateRequiredRuleFields(
        string? ruleId,
        string? controlId,
        string? controlName,
        string? appliesToCategory,
        string? requiredNodeType,
        string? requiredEdgeType,
        string? severity,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(ruleId))
            throw new InvalidOperationException("Each compliance rule must have a RuleId.");

        string idLabel = ruleId.Trim();

        if (string.IsNullOrWhiteSpace(controlId))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires ControlId.");

        if (string.IsNullOrWhiteSpace(controlName))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires ControlName.");

        if (string.IsNullOrWhiteSpace(appliesToCategory))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires AppliesToCategory.");

        if (string.IsNullOrWhiteSpace(requiredNodeType))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires RequiredNodeType.");

        if (string.IsNullOrWhiteSpace(requiredEdgeType))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires RequiredEdgeType.");

        if (string.IsNullOrWhiteSpace(severity))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires Severity.");

        if (string.IsNullOrWhiteSpace(description))
            throw new InvalidOperationException($"Compliance rule '{idLabel}' requires Description.");
    }
}