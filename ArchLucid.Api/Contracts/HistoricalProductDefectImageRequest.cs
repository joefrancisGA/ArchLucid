using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Api.Contracts;

public sealed class HistoricalProductDefectImageRequest
{
    public string Product { get; init; } = "";

    public string Mode { get; init; } = "";

    public string ImageId { get; init; } = "";

    public string EngineBuild { get; init; } = "";

    public string RuntimeVersion { get; init; } = "";

    public string DependencyVersion { get; init; } = "";

    public string ConfigurationVersion { get; init; } = "";

    public string OutputSchema { get; init; } = "";

    public string CanonicalizationVersion { get; init; } = "";

    public HistoricalProductDefectImageBinding ToBinding() => new(
        Product, Mode, ImageId, EngineBuild, RuntimeVersion, DependencyVersion,
        ConfigurationVersion, OutputSchema, CanonicalizationVersion);
}
