using ArchLucid.Application.Common.Analysis;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Fingerprints only the outcome-affecting SecureNow settings.</summary>
public sealed class SecureNowDependencyConfiguration(IConfiguration configuration)
{
    internal string GetFingerprint() => AnalysisDependencyFingerprint.Digest(AnalysisDependencySettings.Snapshot(
        configuration, ["ArchLucid:SecureNowArchitect", "SecureNowArchitect", "InfraEvidence:SecureNowArchitect"]));
}
