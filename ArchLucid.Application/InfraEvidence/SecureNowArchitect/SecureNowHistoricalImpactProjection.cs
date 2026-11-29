using ArchLucid.Application.Common.Analysis;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Projects the path families covered by the persisted receipt, not drift, ranking, or other SecureNow findings.</summary>
internal sealed class SecureNowHistoricalImpactProjection(SecureNowDependencyInputs inputs, ISecureNowAnalysisRecoveryJobs jobs)
    : IHistoricalImpactProjectionReader
{
    public Product ProductKind => Product.SecureNow;

    public async Task<Source?> ReadAsync(ScopeContext scope, Guid snapshotId, CancellationToken ct)
    {
        var key = ProjectScopeKey.From(scope);
        var job = await jobs.TryGetAsync(key, snapshotId, ct);

        if (job is not { Outcome: "succeeded" } || job.SnapshotId != snapshotId ||
            !key.Matches(job.TenantId, job.WorkspaceId, job.ProjectId))
            return null;

        var witness = await inputs.ReadHistoricalWitnessAsync(scope, snapshotId, ct);

        if (witness is not { } verified || verified.RecoveryVersion != job.InputVersion)
            return null;

        var (receipt, recoveryVersion, paths) = verified;
        const string pathStage = "stage:securenow.paths";
        List<ComponentPin> pins =
        [
            new(ComponentKind.Component, "securenow.recovery-protocol", null, recoveryVersion, true),
            new(ComponentKind.Configuration, "securenow.paths.execution-binding", null, receipt.Configuration, true),
        ];
        if (IsDigest(receipt.SettingsSha256))
            pins.Add(new(ComponentKind.Configuration, "securenow.paths.settings", null, receipt.SettingsSha256, true));
        if (IsDigest(receipt.AlgorithmSetVersion))
            pins.Add(new(ComponentKind.Algorithm, "securenow.paths.algorithm-set", null, receipt.AlgorithmSetVersion, true));

        ComponentIdentity[] coverage = pins.Select(pin => new ComponentIdentity(pin.Kind, pin.ComponentId)).ToArray();
        var rows = new List<Row>
        {
            new(pathStage, RecordKind.StageOutput, false, pins, [], coverage),
            new($"assessment:{snapshotId:D}", RecordKind.Assessment, false, [], [new(pathStage, true)]),
        };

        foreach (Guid path in paths)
            rows.Add(new($"path:{path:D}", RecordKind.Finding, false, [], [new(pathStage, true)], coverage));

        if (paths.Length == 0)
            rows.Add(new("negative:securenow.receipt-path-families", RecordKind.NegativeConclusion, false, [], [new(pathStage, true)], coverage));

        return new(snapshotId, Product.SecureNow, AnalysisDependencyFingerprint.Digest(receipt), rows);
    }
}
