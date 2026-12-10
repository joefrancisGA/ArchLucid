using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Core.Hosting;

/// <summary>
///     Host startup binding checks: required configuration for leaves declared by hosting mode.
/// </summary>
public static class HostingModeTerraformLeafHostBindingValidator
{
    public static IReadOnlyList<string> CollectHostBindingErrors(
        IConfiguration configuration,
        string normalizedHostingMode)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedHostingMode);

        HostingModeTerraformLeavesEntry modeEntry = HostingModeTerraformLeavesCatalog.GetModeEntry(normalizedHostingMode);
        HostingModeTerraformLeavesDocument document = HostingModeTerraformLeavesCatalog.Document;

        bool storageInMemory = StorageProviderLooksInMemory(configuration);
        bool agentSimulatorOrEcho = AgentExecutionLooksLikeSimulatorOrEcho(configuration);

        string[]? boundLeaves = configuration.GetSection(ArchLucidCompositionOptions.SectionName)
            .Get<ArchLucidCompositionOptions>()
            ?.BoundTerraformLeaves;

        List<string> errors = [];

        if (boundLeaves is { Length: > 0 })
        {
            HashSet<string> boundSet = new(boundLeaves.Where(static p => !string.IsNullOrWhiteSpace(p)), StringComparer.Ordinal);

            foreach (string requiredLeaf in modeEntry.RequiredLeaves)
            {
                if (!boundSet.Contains(requiredLeaf))
                {
                    errors.Add(
                        $"ArchLucid:Composition:BoundTerraformLeaves is missing required leaf '{requiredLeaf}' for hosting mode '{normalizedHostingMode}'.");
                }
            }

            if (string.Equals(normalizedHostingMode, SecureNowHostingModes.InTenant, StringComparison.Ordinal))
            {
                foreach (string forbiddenLeaf in modeEntry.ForbiddenHostedOnlyLeaves)
                {
                    if (boundSet.Contains(forbiddenLeaf))
                    {
                        errors.Add(
                            $"ArchLucid:Composition:BoundTerraformLeaves must not list hosted-only leaf '{forbiddenLeaf}' when SecureNow:Hosting is InTenant.");
                    }
                }
            }
        }
        else if (string.Equals(normalizedHostingMode, SecureNowHostingModes.InTenant, StringComparison.Ordinal))
        {
            errors.Add(
                "ArchLucid:Composition:BoundTerraformLeaves must be specified and non-empty when SecureNow:Hosting is InTenant.");
        }

        foreach (string requiredLeaf in modeEntry.RequiredLeaves)
        {
            if (!document.LeafHostBindings.TryGetValue(requiredLeaf, out LeafHostBindingEntry? binding)
                || binding is null)
            {
                continue;
            }

            if (storageInMemory && binding.SkipWhenStorageInMemory)
            {
                continue;
            }

            if (agentSimulatorOrEcho && binding.SkipWhenAgentSimulatorOrEcho)
            {
                continue;
            }

            foreach (string configurationKey in binding.ConfigurationKeys)
            {
                if (string.IsNullOrWhiteSpace(configuration[configurationKey]))
                {
                    errors.Add(
                        $"Hosting mode '{normalizedHostingMode}' binds Terraform leaf '{requiredLeaf}' but configuration key '{configurationKey}' is missing or blank.");
                }
            }

            foreach ((string configurationKey, List<string> allowedValues) in binding.RequiredConfigurationValues)
            {
                string? actual = configuration[configurationKey]?.Trim();

                if (string.IsNullOrWhiteSpace(actual))
                {
                    continue;
                }

                if (allowedValues.Any(value => string.Equals(value, actual, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                errors.Add(
                    $"Configuration key '{configurationKey}' must be one of [{string.Join(", ", allowedValues)}] when hosting mode is '{normalizedHostingMode}' (got '{actual}').");
            }
        }

        return errors;
    }

    private static bool StorageProviderLooksInMemory(IConfiguration configuration)
    {
        string? storageProvider = configuration["ArchLucid:StorageProvider"]?.Trim();

        return string.Equals(storageProvider, "InMemory", StringComparison.OrdinalIgnoreCase);
    }

    private static bool AgentExecutionLooksLikeSimulatorOrEcho(IConfiguration configuration)
    {
        string? agentMode = configuration["AgentExecution:Mode"]?.Trim();
        bool isSimulator = string.IsNullOrWhiteSpace(agentMode)
            || string.Equals(agentMode, "Simulator", StringComparison.OrdinalIgnoreCase);

        if (isSimulator)
        {
            return true;
        }

        string? completionClient = configuration["AgentExecution:CompletionClient"]?.Trim();

        return string.Equals(completionClient, "Echo", StringComparison.OrdinalIgnoreCase);
    }
}