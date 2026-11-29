using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.Common.Analysis;

/// <summary>Deterministic configuration input for dependency identity.</summary>
internal static class AnalysisDependencySettings
{
    internal static KeyValuePair<string, string?>[] Snapshot(IConfiguration configuration, string[] paths) =>
        paths.SelectMany(path => configuration.GetSection(path).AsEnumerable())
            .OrderBy(item => item.Key, StringComparer.Ordinal)
            .ToArray();
}
