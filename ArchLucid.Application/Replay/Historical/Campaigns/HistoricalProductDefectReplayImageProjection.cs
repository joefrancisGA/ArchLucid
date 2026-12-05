using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Maps operator-maintained defect image bindings onto the recorded replay approval row shape.</summary>
internal static class HistoricalProductDefectReplayImageProjection
{
    internal static RecordedReplayImage ToRecordedReplayImage(HistoricalProductDefectImageBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        return new(
            ParseProduct(binding.Product),
            ParseMode(binding.Mode),
            new(
                binding.EngineBuild,
                binding.RuntimeVersion,
                binding.DependencyVersion,
                binding.ConfigurationVersion,
                binding.OutputSchema,
                binding.CanonicalizationVersion),
            binding.ImageId);
    }

    private static HistoricalReplayProduct ParseProduct(string product) => product switch
    {
        "ArchLucid" => HistoricalReplayProduct.ArchLucid,
        "SecureNow" => HistoricalReplayProduct.SecureNow,
        _ => throw new ArgumentException("Product is not a supported historical replay product.", nameof(product)),
    };

    private static HistoricalReplayMode ParseMode(string mode) => mode switch
    {
        "RecordedTyped" => HistoricalReplayMode.RecordedTyped,
        "RecordedRaw" => HistoricalReplayMode.RecordedRaw,
        _ => throw new ArgumentException("Mode is not a supported recorded replay mode.", nameof(mode)),
    };
}