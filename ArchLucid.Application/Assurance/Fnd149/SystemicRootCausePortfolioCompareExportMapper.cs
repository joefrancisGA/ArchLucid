using System.Text;
using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd150;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Assurance.Fnd149;

/// <summary>Maps portfolio compare per-option concentration outputs to the FND-149 offline export envelope.</summary>
public static class SystemicRootCausePortfolioCompareExportMapper
{
    public const string Scope = "fnd149-portfolio-compare-per-option-export";

    private static readonly JsonSerializerOptions ExportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DictionaryKeyPolicy = null,
        WriteIndented = false,
    };

    public static SystemicRootCausePortfolioCompareOfflineExportDocument Map(
        string runId,
        string releaseSha,
        SystemicRootCausePortfolioCompareResponse compare)
    {
        ArgumentNullException.ThrowIfNull(compare);

        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new ArgumentException("Run id is required.", nameof(runId));
        }

        if (releaseSha.Length != 40 || !releaseSha.All(Uri.IsHexDigit))
        {
            throw new ArgumentException("Expected a 40-character lowercase git revision.", nameof(releaseSha));
        }

        return new SystemicRootCausePortfolioCompareOfflineExportDocument
        {
            ReleaseSha = releaseSha,
            RunId = runId,
            SecondOrderBlocksRecommendation = compare.SecondOrderBlocksRecommendation,
            AdvisoryGaps = compare.AdvisoryGaps.ToList(),
            SecondOrderAdvisoryGaps = compare.SecondOrderAdvisoryGaps.ToList(),
            PerOptionConcentrationContingencySimulations = compare.PerOptionConcentrationContingencySimulations.ToList(),
            PerOptionConcentrationGraphPreviews = compare.PerOptionConcentrationGraphPreviews.ToList(),
        };
    }

    public static byte[] CanonicalExportBytes(SystemicRootCausePortfolioCompareOfflineExportDocument export) =>
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(export, ExportJsonOptions));

    public static string CanonicalExportSha256Hex(SystemicRootCausePortfolioCompareOfflineExportDocument export) =>
        Fnd150CanonicalJson.Sha256Hex(JsonDocument.Parse(CanonicalExportBytes(export)).RootElement);
}