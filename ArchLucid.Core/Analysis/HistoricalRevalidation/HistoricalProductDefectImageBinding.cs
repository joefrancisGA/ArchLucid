namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>One approved corrected replay image for a single historical-replay product.</summary>
public sealed record HistoricalProductDefectImageBinding(
    string Product,
    string Mode,
    string ImageId,
    string EngineBuild,
    string RuntimeVersion,
    string DependencyVersion,
    string ConfigurationVersion,
    string OutputSchema,
    string CanonicalizationVersion);
