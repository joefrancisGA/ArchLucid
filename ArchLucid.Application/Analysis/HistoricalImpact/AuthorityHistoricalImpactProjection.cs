using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Queries;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Analysis.HistoricalImpact;

/// <summary>Maps committed Authority output IDs and successful recovery bindings without reconstructing old inputs.</summary>
internal sealed class AuthorityHistoricalImpactProjection(
    IAuthorityQueryService runs, IManifestHashService hashes, IAnalysisRecoveryRepository checkpoints, IAuditRepository audit)
    : IHistoricalImpactProjectionReader
{
    private const string Context = AuthorityPipelineStageNames.ContextIngestion;
    private const string Graph = AuthorityPipelineStageNames.Graph;
    private const string Findings = AuthorityPipelineStageNames.Findings;
    private const string Publication = AuthorityDependencyGraph.Publish;

    public Product ProductKind => Product.Authority;

    public async Task<Source?> ReadAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        var key = ProjectScopeKey.From(scope);
        RunDetailDto? detail = await runs.GetRunDetailAsync(scope, runId, ct);

        if (detail is not { Run: { } run, GoldenManifest: { } manifest } ||
            run.RunId != runId || !key.Matches(run.TenantId, run.WorkspaceId, run.ScopeProjectId) ||
            run.LegacyRunStatus != "Committed" || run.CompletedUtc is null ||
            manifest.RunId != runId || !key.Matches(manifest.TenantId, manifest.WorkspaceId, manifest.ProjectId) ||
            manifest.ManifestId == Guid.Empty || manifest.ManifestId != run.GoldenManifestId ||
            !IsDigest(manifest.ManifestHash) || !string.Equals(hashes.ComputeHash(manifest), manifest.ManifestHash, StringComparison.OrdinalIgnoreCase))
            return null;

        var rows = new List<Row>();
        string context = RecordId(Context, manifest.ContextSnapshotId);
        string graph = RecordId(Graph, manifest.GraphSnapshotId);
        string findings = RecordId(Findings, manifest.FindingsSnapshotId);
        string decision = RecordId(Publication, manifest.ManifestId);

        bool hasContext = manifest.ContextSnapshotId != Guid.Empty && manifest.ContextSnapshotId == run.ContextSnapshotId &&
            detail.ContextSnapshot is { } contextSnapshot && contextSnapshot.SnapshotId == manifest.ContextSnapshotId &&
            contextSnapshot.RunId == runId;
        bool hasGraph = manifest.GraphSnapshotId != Guid.Empty && manifest.GraphSnapshotId == run.GraphSnapshotId &&
            detail.GraphSnapshot is { } graphSnapshot && graphSnapshot.GraphSnapshotId == manifest.GraphSnapshotId &&
            graphSnapshot.ContextSnapshotId == manifest.ContextSnapshotId && graphSnapshot.RunId == runId;
        bool hasFindings = manifest.FindingsSnapshotId != Guid.Empty && manifest.FindingsSnapshotId == run.FindingsSnapshotId &&
            detail.FindingsSnapshot is { } snapshot && snapshot.RunId == runId &&
            snapshot.FindingsSnapshotId == manifest.FindingsSnapshotId &&
            snapshot.GraphSnapshotId == manifest.GraphSnapshotId && snapshot.ContextSnapshotId == manifest.ContextSnapshotId;

        var stages = new Dictionary<string, (string Id, Guid Output, bool Retained)>(StringComparer.Ordinal)
        {
            [Context] = (context, manifest.ContextSnapshotId, hasContext),
            [Graph] = (graph, manifest.GraphSnapshotId, hasGraph),
            [Findings] = (findings, manifest.FindingsSnapshotId, hasFindings),
            [Publication] = (decision, manifest.ManifestId, true)
        };
        var claims = new Dictionary<string, AnalysisRecoveryClaim>(StringComparer.Ordinal);

        foreach (var (stage, output) in stages)
        {
            if (!output.Retained)
                continue;

            var claim = await checkpoints.ReadAsync(new AnalysisRecoveryStageKey(key, "authority", runId, stage), ct);

            if (claim is { State: "succeeded", ResultReference: { } pointer } &&
                Guid.TryParseExact(pointer, "D", out Guid id) && id == output.Output && IsDigest(claim.InputVersion))
                claims.Add(stage, claim);
        }

        var evidence = await AuthorityHistoricalGraphEvidence.ReadAsync(audit, key, runId, claims, ct);
        foreach (string stage in AuthorityDependencyGraph.Definition.Order.Where(stage => stage != Publication && stages[stage].Retained))
            rows.Add(BuildStage(stage));

        Row seal = BuildStage(Publication);
        var policy = PolicyPin(manifest);
        rows.Add(policy is null ? seal : seal with
        {
            Components = [.. seal.Components, policy],
            CompleteFor = [new(policy.Kind, policy.ComponentId)]
        });
        rows.Add(new($"assessment:{runId:D}", RecordKind.Assessment, false, [], [new(decision, true)]));

        if (hasFindings)
        {
            foreach (string id in detail.FindingsSnapshot!.Findings.Select(finding => finding.FindingId)
                .Where(IsIdentity).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            {
                rows.Add(new($"finding:{id}", RecordKind.Finding, false, [], [new(findings, true)]));
            }
        }

        if (hasFindings && detail.FindingsSnapshot is { Findings.Count: 0, ChecklistCoverage.Count: 0, WithheldFindings.Count: 0 } evaluated
            && AuthorityAnalysisCoverage.Evaluate(evaluated).CanAssertAbsence)
            rows.Add(new("negative:authority.evaluated-findings", RecordKind.NegativeConclusion, false, [], [new(findings, true)]));

        return new(runId, Product.Authority, manifest.ManifestHash.ToUpperInvariant(), rows);

        Row BuildStage(string stage)
        {
            List<ComponentPin> components = [];
            if (claims.TryGetValue(stage, out var claim))
                components.Add(new(ComponentKind.Configuration, $"authority.{stage}.input-binding", null, claim.InputVersion, true));

            if (evidence.TryGetValue(stage, out var recorded))
            {
                components.AddRange(recorded.Select(pin => pin.Key switch
                {
                    "Configuration" => new ComponentPin(ComponentKind.Configuration, $"authority.{stage}.configuration", null, pin.Value, true),
                    "RequestAndEngine" => new ComponentPin(ComponentKind.Component, "authority.request-engine-binding", null, pin.Value, true),
                    "Policy" when stage != Context && pin.Value != AuthorityHistoricalGraphEvidence.NullDigest =>
                        new ComponentPin(ComponentKind.Policy, "authority.policy-set-binding", null, pin.Value, true),
                    _ => null
                }).OfType<ComponentPin>());
            }

            var inputs = AuthorityDependencyGraph.Definition.Requirements(stage)
                .Select(input => new InputLink(stages[input].Id, stages[input].Retained)).ToArray();
            return new(stages[stage].Id, RecordKind.StageOutput, false, components, inputs);
        }
    }

    private static ComponentPin? PolicyPin(ManifestDocument manifest)
    {
        string? hash = manifest.RuleSetHash;

        if (hash?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true)
            hash = hash[7..];

        string? version = IsIdentity(manifest.RuleSetVersion) ? manifest.RuleSetVersion : null;
        return IsIdentity(manifest.RuleSetId) && IsDigest(hash)
            ? new(ComponentKind.Policy, manifest.RuleSetId, version, hash, true) : null;
    }

    private static string RecordId(string stage, Guid id) => $"stage:{stage}:{id:D}";
}
