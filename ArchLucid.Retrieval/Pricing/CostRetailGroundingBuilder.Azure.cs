using System.Text;
using System.Text.RegularExpressions;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;

namespace ArchLucid.Retrieval.Pricing;

public static partial class CostRetailGroundingBuilder
{
    private static readonly Regex AzureRegionTokenPattern =
        new(@"\b(eastus|eastus2|westus2|centralus|westeurope|northeurope|uksouth)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AzureSkuTokenPattern =
        new(@"\b(Standard_[A-Za-z0-9_]+|P\d{1,2})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static CostRetailGroundingResult BuildAzure(
        ArchitectureRequest request,
        AgentEvidencePackage evidence,
        IAzureRetailPriceStructuredLookup lookup,
        CloudProvider provider)
    {
        string region = ResolveAzureRegion(request, evidence);
        IReadOnlyList<CostRetailProbe> probes = ResolveAzureProbes(request, evidence);
        List<CostRetailCitationRow> citedRows = [];

        foreach (CostRetailProbe probe in probes)
        {
            if (!lookup.TryLookup(probe.ServiceName, region, probe.Sku, out AzureRetailPriceRow row))
                continue;

            citedRows.Add(new CostRetailCitationRow(
                CloudProvider.Azure,
                row.ServiceName,
                row.Region,
                row.Sku,
                row.UnitPriceUsd,
                row.CurrencyCode,
                row.IsHeuristicFallback));
        }

        bool groundingMissing = citedRows.Count == 0;
        string block = FormatAzurePromptBlock(citedRows, lookup, groundingMissing);

        return new CostRetailGroundingResult(block, citedRows, groundingMissing, SkippedRetailGrounding: false, provider);
    }

    private static string ResolveAzureRegion(ArchitectureRequest request, AgentEvidencePackage evidence)
    {
        foreach (string source in EnumerateRegionSources(request, evidence))
        {
            Match match = AzureRegionTokenPattern.Match(source);

            if (match.Success)
                return match.Groups[1].Value.ToLowerInvariant();
        }

        return "eastus";
    }

    private static IReadOnlyList<CostRetailProbe> ResolveAzureProbes(ArchitectureRequest request, AgentEvidencePackage evidence)
    {
        HashSet<string> skuHints = new(StringComparer.OrdinalIgnoreCase);

        foreach (string source in EnumerateSkuSources(request, evidence))
        {
            foreach (Match match in AzureSkuTokenPattern.Matches(source))
                skuHints.Add(match.Groups[1].Value);
        }

        if (skuHints.Count == 0)
            skuHints.Add("Standard_D2s_v5");

        List<CostRetailProbe> probes = [];

        foreach (string sku in skuHints.Take(3))
        {
            // The SKU pattern admits only Standard_ VM SKUs and P-series managed disk SKUs.
            string serviceName = sku.StartsWith("P", StringComparison.OrdinalIgnoreCase) ? "Storage" : "Virtual Machines";
            probes.Add(new CostRetailProbe(serviceName, sku));
        }

        return probes;
    }

    private static string FormatAzurePromptBlock(
        IReadOnlyList<CostRetailCitationRow> citedRows,
        IAzureRetailPriceStructuredLookup lookup,
        bool groundingMissing)
    {
        StringBuilder sb = new();
        sb.AppendLine("Azure Retail Prices grounding (RAG-V1-003):");
        sb.AppendLine("- Quote Azure infrastructure USD only when CloudProvider is Azure.");
        sb.AppendLine("- When quoting USD infrastructure figures, cite at least one row below or mark the estimate as non-cited.");

        if (groundingMissing)
        {
            sb.AppendLine("- groundingMissing: true — no Retail row matched; avoid precise USD totals or label estimates as illustrative only.");
            return sb.ToString();
        }

        sb.AppendLine("- groundingMissing: false — cite these rows in evidenceRefs or finding messages when stating USD amounts:");

        foreach (CostRetailCitationRow cited in citedRows)
        {
            AzureRetailPriceRow row = new(
                cited.ServiceName,
                cited.Sku,
                cited.Region,
                cited.Sku,
                cited.EstimatedMonthlyUsd,
                cited.CurrencyCode,
                cited.IsHeuristicFallback);

            sb.AppendLine("  • " + lookup.FormatForPrompt(row));
        }

        return sb.ToString();
    }
}
