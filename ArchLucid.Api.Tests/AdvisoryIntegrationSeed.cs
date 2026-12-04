using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Advisory.Scheduling;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.DependencyInjection;

using AuthorityGoldenManifestRepository = ArchLucid.Core.Manifest.IGoldenManifestRepository;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Shared authority run graph for advisory HTTP integration tests (<see cref="AlertLifecycleIntegrationTests" />,
///     digest delivery lifecycle, Ask thread tests). Seeds the full Runs → snapshot chain → golden manifest order required
///     when <c>ArchLucid:StorageProvider=Sql</c> (migration 212 trusted FK constraints).
/// </summary>
public static class AdvisoryIntegrationSeed
{
    /// <summary>
    ///     Inserts one authority run + golden manifest for <see cref="ScopeIds" /> defaults and project slug <c>default</c>.
    /// </summary>
    /// <returns>The seeded run id (useful for Ask tests that need a run anchor).</returns>
    public static async Task<Guid> SeedDefaultScopeAuthorityRunAsync(
        IServiceProvider services, CancellationToken ct, bool pinTemporalSnapshotChain = false,
        Action<RunRecord, GraphSnapshot>? configureGraph = null,
        Action<ManifestDocument, IManifestHashService>? configureManifest = null,
        Action<FindingsSnapshot>? configureFindings = null)
    {
        using IServiceScope scope = services.CreateScope();
        IServiceProvider serviceProvider = scope.ServiceProvider;
        AuthorityGoldenManifestRepository goldenRepo =
            serviceProvider.GetRequiredService<AuthorityGoldenManifestRepository>();
        IRunRepository runRepo = serviceProvider.GetRequiredService<IRunRepository>();
        IContextSnapshotRepository contextSnapshotRepo =
            serviceProvider.GetRequiredService<IContextSnapshotRepository>();
        IGraphSnapshotRepository graphSnapshotRepo =
            serviceProvider.GetRequiredService<IGraphSnapshotRepository>();
        IFindingsSnapshotRepository findingsSnapshotRepo =
            serviceProvider.GetRequiredService<IFindingsSnapshotRepository>();
        IDecisionTraceRepository decisionTraceRepo =
            serviceProvider.GetRequiredService<IDecisionTraceRepository>();
        IManifestHashService manifestHashService =
            serviceProvider.GetRequiredService<IManifestHashService>();

        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        Guid contextSnapshotId = Guid.NewGuid();
        Guid graphSnapshotId = Guid.NewGuid();
        Guid findingsSnapshotId = Guid.NewGuid();
        Guid decisionTraceId = Guid.NewGuid();
        DateTime createdUtc = TimeProvider.System.UtcNowDateTime();
        string projectSlug = AdvisoryScanSchedule.DefaultProjectSlug;

        RunRecord run = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ScopeProjectId = ScopeIds.DefaultProject,
            RunId = runId,
            ProjectId = projectSlug,
            CreatedUtc = createdUtc,
            // Persist the full seeded authority lineage on the run header unless the
            // temporal HTTP fixture defers anchors until child snapshots exist.
            ContextSnapshotId = pinTemporalSnapshotChain ? null : contextSnapshotId,
            GraphSnapshotId = pinTemporalSnapshotChain ? null : graphSnapshotId,
            FindingsSnapshotId = pinTemporalSnapshotChain ? null : findingsSnapshotId,
            DecisionTraceId = pinTemporalSnapshotChain ? null : decisionTraceId,
            GoldenManifestId = pinTemporalSnapshotChain ? null : manifestId
        };

        GraphSnapshot graph = new()
        {
            GraphSnapshotId = graphSnapshotId,
            ContextSnapshotId = contextSnapshotId,
            RunId = runId,
            CreatedUtc = createdUtc
        };
        configureGraph?.Invoke(run, graph);

        // Authority chain FK order: Runs → ContextSnapshots → GraphSnapshots → FindingsSnapshots → DecisioningTraces → GoldenManifests.
        await runRepo.SaveAsync(run, ct);

        await contextSnapshotRepo.SaveAsync(
            new ContextSnapshot
            {
                SnapshotId = contextSnapshotId,
                RunId = runId,
                ProjectId = projectSlug,
                CreatedUtc = createdUtc
            },
            ct);

        await graphSnapshotRepo.SaveAsync(graph, ct);

        FindingsSnapshot findings = new()
        {
            FindingsSnapshotId = findingsSnapshotId,
            RunId = runId,
            ContextSnapshotId = contextSnapshotId,
            GraphSnapshotId = graphSnapshotId,
            CreatedUtc = createdUtc
        };
        configureFindings?.Invoke(findings);
        await findingsSnapshotRepo.SaveAsync(findings, ct);

        await decisionTraceRepo.SaveAsync(
            RuleAuditTraceDto.From(
                new RuleAuditTracePayload
                {
                    TenantId = ScopeIds.DefaultTenant,
                    WorkspaceId = ScopeIds.DefaultWorkspace,
                    ProjectId = ScopeIds.DefaultProject,
                    DecisionTraceId = decisionTraceId,
                    RunId = runId,
                    CreatedUtc = createdUtc,
                    RuleSetId = "test-rs",
                    RuleSetVersion = "1",
                    RuleSetHash = "test-rh",
                    ContextSnapshotId = contextSnapshotId,
                    GraphSnapshotId = graphSnapshotId,
                    FindingsSnapshotId = findingsSnapshotId
                }),
            ct);

        if (pinTemporalSnapshotChain)
        {
            // The temporal SQL resolver requires Runs.GraphSnapshotId, not
            // merely an independently stored GraphSnapshots row. Persist
            // all source anchors together before sealing GoldenManifestId.
            // Ordinary advisory integration seeds retain their prior shape.
            run.ContextSnapshotId = contextSnapshotId;
            run.GraphSnapshotId = graphSnapshotId;
            run.FindingsSnapshotId = findingsSnapshotId;
            run.DecisionTraceId = decisionTraceId;
            run.GoldenManifestId = manifestId;
            await runRepo.UpdateAsync(run, ct);
        }

        ManifestDocument manifest = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
            ManifestId = manifestId,
            RunId = runId,
            ContextSnapshotId = contextSnapshotId,
            GraphSnapshotId = graphSnapshotId,
            FindingsSnapshotId = findingsSnapshotId,
            DecisionTraceId = decisionTraceId,
            CreatedUtc = createdUtc,
            RuleSetId = "test-rs",
            RuleSetVersion = "1",
            RuleSetHash = "test-rh"
        };
        manifest.Security.Gaps.Add("Integration seed: storage account not encrypted at rest");

        configureManifest?.Invoke(manifest, manifestHashService);
        manifest.ManifestHash = manifestHashService.ComputeHash(manifest);

        await goldenRepo.SaveAsync(manifest, ct);

        return runId;
    }
}
