using System.Text;
using System.Text.Json;
using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Assurance.Fnd150;

/// <summary>Exports FND-150 architecture-run receipts for offline harness validation (FND-147).</summary>
public static class SecondOrderRiskArchitectureRunReceiptExportMapper
{
    private static readonly JsonSerializerOptions ExportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DictionaryKeyPolicy = null,
        WriteIndented = false,
    };
    public static SecondOrderRiskArchitectureRunReceiptExportDocument Map(
        SecondOrderRiskAssuranceReceiptResponse receipt,
        string releaseSha)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        if (releaseSha.Length != 40 || !releaseSha.All(Uri.IsHexDigit))
        {
            throw new ArgumentException("Expected a 40-character lowercase git revision.", nameof(releaseSha));
        }

        IReadOnlyList<string> advisoryGaps = receipt.SecondOrderAdvisoryGaps;
        List<string> introduced = [];
        List<string> removed = [];
        List<string> unresolved = [];
        List<string> retained = [];

        foreach (string gap in advisoryGaps)
        {
            MapGapToken(gap, introduced, removed, unresolved, retained);
        }

        string predictionGate = ResolvePredictionGate(receipt.SecondOrderBlocksRecommendation, receipt.EvidenceGaps, advisoryGaps);

        return new SecondOrderRiskArchitectureRunReceiptExportDocument
        {
            ReleaseSha = releaseSha,
            Product = receipt.Product,
            RunId = receipt.RunId,
            SecondOrderBlocksRecommendation = receipt.SecondOrderBlocksRecommendation,
            SecondOrderAdvisoryGaps = advisoryGaps.ToList(),
            EvidenceGaps = receipt.EvidenceGaps.ToList(),
            OfflineHarnessParity = new SecondOrderOfflineHarnessParityReceipt
            {
                MappedPredictionGate = predictionGate,
                DeltaIntroduced = introduced.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
                DeltaRemoved = removed.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
                DeltaUnresolved = unresolved.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
                DeltaRetained = retained.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            },
        };
    }

    public static byte[] CanonicalExportBytes(SecondOrderRiskArchitectureRunReceiptExportDocument export) =>
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(export, ExportJsonOptions));

    public static string CanonicalExportSha256Hex(SecondOrderRiskArchitectureRunReceiptExportDocument export) =>
        Fnd150CanonicalJson.Sha256Hex(JsonDocument.Parse(CanonicalExportBytes(export)).RootElement);

    private static string ResolvePredictionGate(
        bool blocksRecommendation,
        IReadOnlyList<string> evidenceGaps,
        IReadOnlyList<string> advisoryGaps)
    {
        if (blocksRecommendation)
        {
            return "block";
        }

        if (evidenceGaps.Count > 0
            || advisoryGaps.Any(static gap => gap.StartsWith("concentration_completeness:", StringComparison.Ordinal))
            || advisoryGaps.Any(static gap => gap.StartsWith("privilege_concentration_hypothesis:", StringComparison.Ordinal))
            || advisoryGaps.Any(static gap => gap.StartsWith("attack_path_counterfactual:", StringComparison.Ordinal))
            || advisoryGaps.Any(static gap => gap.StartsWith("attack_path_incremental:unresolved:", StringComparison.Ordinal))
            || SystemicRootCausePortfolioSecondOrderGapPolicy.RequiresHumanApprovalForReadyOption(advisoryGaps))
        {
            return "hold";
        }

        return "eligible";
    }

    private static void MapGapToken(
        string gap,
        List<string> introduced,
        List<string> removed,
        List<string> unresolved,
        List<string> retained)
    {
        if (gap.StartsWith("concentration_definite:", StringComparison.Ordinal))
        {
            string[] tokens = gap.Split(':', 3);

            if (tokens.Length == 3)
            {
                foreach (string service in tokens[2].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    introduced.Add($"fault/concentration_definite/{service}");
                }
            }

            return;
        }

        if (gap.StartsWith("privilege_concentration:resource:", StringComparison.Ordinal))
        {
            introduced.Add($"privilege/{gap["privilege_concentration:resource:".Length..]}");
            return;
        }

        if (gap.StartsWith("privilege_concentration_hypothesis:path:", StringComparison.Ordinal))
        {
            unresolved.Add($"path_hypothesis/{gap["privilege_concentration_hypothesis:path:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_counterfactual:removed:", StringComparison.Ordinal))
        {
            removed.Add($"path/{gap["attack_path_counterfactual:removed:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_counterfactual:introduced:", StringComparison.Ordinal))
        {
            introduced.Add($"path/{gap["attack_path_counterfactual:introduced:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_incremental:invalidated:", StringComparison.Ordinal))
        {
            removed.Add($"path/{gap["attack_path_incremental:invalidated:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_incremental:retained:", StringComparison.Ordinal))
        {
            retained.Add($"path/{gap["attack_path_incremental:retained:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_incremental:unresolved:", StringComparison.Ordinal))
        {
            unresolved.Add($"path/{gap["attack_path_incremental:unresolved:".Length..]}");
            return;
        }

        if (gap.StartsWith("attack_path_hop_invalidation:", StringComparison.Ordinal))
        {
            string remainder = gap["attack_path_hop_invalidation:".Length..];
            introduced.Add($"hop_invalidation/{remainder}");
            return;
        }

        if (gap.StartsWith("portfolio_dependency_edge_invalidation_transitive:", StringComparison.Ordinal))
        {
            string remainder = gap["portfolio_dependency_edge_invalidation_transitive:".Length..];
            introduced.Add($"dependency_edge_invalidation_transitive/{remainder}");
            return;
        }

        if (gap.StartsWith("portfolio_dependency_edge_invalidation:", StringComparison.Ordinal))
        {
            string remainder = gap["portfolio_dependency_edge_invalidation:".Length..];
            introduced.Add($"dependency_edge_invalidation/{remainder}");
            return;
        }

        if (gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal)
            && !gap.StartsWith("shared_failure_domain_hypothesis:", StringComparison.Ordinal))
        {
            introduced.Add($"shared/{gap["shared_failure_domain:".Length..]}");
        }
    }
}