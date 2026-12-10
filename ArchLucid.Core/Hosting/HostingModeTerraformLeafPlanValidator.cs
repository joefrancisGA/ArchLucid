namespace ArchLucid.Core.Hosting;

/// <summary>
///     Validates a Terraform plan/apply root list against the FND-199 hosting-mode declaration.
/// </summary>
public static class HostingModeTerraformLeafPlanValidator
{
    public static IReadOnlyList<string> CollectPlanErrors(
        string normalizedHostingMode,
        IReadOnlyCollection<string> selectedTerraformRoots)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedHostingMode);
        ArgumentNullException.ThrowIfNull(selectedTerraformRoots);

        HostingModeTerraformLeavesEntry modeEntry = HostingModeTerraformLeavesCatalog.GetModeEntry(normalizedHostingMode);
        HashSet<string> selected = new(
            selectedTerraformRoots.Where(static p => !string.IsNullOrWhiteSpace(p)).Select(static p => p.Trim()),
            StringComparer.Ordinal);

        List<string> errors = [];

        foreach (string requiredLeaf in modeEntry.RequiredLeaves)
        {
            if (!selected.Contains(requiredLeaf))
            {
                errors.Add(
                    $"Terraform plan for hosting mode '{normalizedHostingMode}' is missing required leaf '{requiredLeaf}'.");
            }
        }

        if (string.Equals(normalizedHostingMode, SecureNowHostingModes.InTenant, StringComparison.Ordinal))
        {
            foreach (string forbiddenLeaf in modeEntry.ForbiddenHostedOnlyLeaves)
            {
                if (selected.Contains(forbiddenLeaf))
                {
                    errors.Add(
                        $"Terraform plan for hosting mode 'InTenant' must not include hosted-only leaf '{forbiddenLeaf}'.");
                }
            }
        }

        return errors;
    }
}