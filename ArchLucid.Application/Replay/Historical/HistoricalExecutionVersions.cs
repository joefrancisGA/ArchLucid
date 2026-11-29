namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalExecutionVersions(string EngineBuild, string RuntimeVersion, string DependencyVersion,
    string ConfigurationVersion, string OutputSchema, string CanonicalizationVersion);
