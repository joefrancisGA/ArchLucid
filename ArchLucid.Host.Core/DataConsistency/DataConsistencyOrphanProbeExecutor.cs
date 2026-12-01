using System.Data.Common;

using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Core.DataConsistency;

/// <summary>
/// One-shot orphan counts + optional dry-run samples (same logic as <see cref="Hosted.DataConsistencyOrphanProbeHostedService"/> loop body).
/// </summary>
public sealed partial class DataConsistencyOrphanProbeExecutor(
    IOptionsMonitor<DataConsistencyProbeOptions> optionsMonitor,
    IOptionsMonitor<DataConsistencyEnforcementOptions> enforcementOptionsMonitor,
    IOptionsMonitor<SqlTopologyOptions> topologyOptions,
    IDbConnectionFactory connectionFactory,
    IOptions<ArchLucidOptions> archLucidOptions,
    IServiceScopeFactory scopeFactory,
    ILogger<DataConsistencyOrphanProbeExecutor> logger) : IDataConsistencyOrphanProbeExecutor
{
    private const int TenantBreakdownTopN = 8;

    private readonly IOptionsMonitor<DataConsistencyProbeOptions> _optionsMonitor =
        optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));

    private readonly IOptionsMonitor<DataConsistencyEnforcementOptions> _enforcementOptionsMonitor =
        enforcementOptionsMonitor ?? throw new ArgumentNullException(nameof(enforcementOptionsMonitor));

    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions =
        topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));

    private readonly IDbConnectionFactory _connectionFactory =
        connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));

    private readonly IOptions<ArchLucidOptions> _archLucidOptions =
        archLucidOptions ?? throw new ArgumentNullException(nameof(archLucidOptions));

    // IServiceScopeFactory is used instead of injecting IAuditService directly because this class
    // is a singleton and IAuditService is scoped (it captures IHttpContextAccessor). A scope is
    // created only when an audit write is actually needed (auto-remediation path).
    private readonly IServiceScopeFactory _scopeFactory =
        scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

    private readonly ILogger<DataConsistencyOrphanProbeExecutor> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>When storage is in-memory, returns immediately without opening SQL.</summary>
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        if (ArchLucidOptions.EffectiveIsInMemory(_archLucidOptions.Value.StorageProvider))
            return;

        DataConsistencyProbeOptions snapshot = _optionsMonitor.CurrentValue;

        if (!snapshot.OrphanProbeEnabled)
            return;

        int sampleCap = Math.Clamp(snapshot.OrphanProbeRemediationDryRunLogMaxRows, 0, 500);

        cancellationToken.ThrowIfCancellationRequested();

        // This probe scans a tenant product catalog. Without explicit ambient scope, a background
        // caller can resolve a nonempty development default even though no tenant was selected.
        Guid tenantId = AmbientScopeContext.CurrentOverride?.TenantId ?? Guid.Empty;
        if (_topologyOptions.CurrentValue.Mode == SqlTopologyMode.SystemWithPerTenantCatalogs &&
            (tenantId == Guid.Empty || tenantId == ScopeIds.DefaultTenant))
            throw new TenantIsolationException("The orphan probe requires an explicit tenant job scope in per-tenant SQL topology.");

        await using DbConnection connection =
            (DbConnection)await _connectionFactory.CreateOpenTenantConnectionAsync(cancellationToken).ConfigureAwait(false);

        Dictionary<string, long> orphanCounts = new(StringComparer.OrdinalIgnoreCase);

        foreach (DataConsistencyOrphanProbeRegistration registration in DataConsistencyOrphanProbeRegistry.BackgroundProbed)
        {
            string countSql = DataConsistencyOrphanProbeRegistry.ResolveBackgroundProbeCountSql(registration);
            long count = await LogAndCountOrphansAsync(
                    connection,
                    countSql,
                    registration.TableName,
                    registration.ColumnName,
                    cancellationToken)
                .ConfigureAwait(false);

            orphanCounts[registration.TableName] = count;
        }

        await RunHeaderRepointProbesAsync(connection, cancellationToken).ConfigureAwait(false);

        long goldenCount = orphanCounts["GoldenManifests"];
        long findingsCount = orphanCounts["FindingsSnapshots"];
        long contextCount = orphanCounts["ContextSnapshots"];
        long graphCount = orphanCounts["GraphSnapshots"];
        long artifactCount = orphanCounts["ArtifactBundles"];

        await ApplyEnforcementAsync(
                connection,
                goldenCount,
                findingsCount,
                contextCount,
                graphCount,
                cancellationToken)
            .ConfigureAwait(false);

        if (sampleCap <= 0)
            return;

        bool anyOrphans =
            goldenCount > 0
            || findingsCount > 0
            || contextCount > 0
            || graphCount > 0
            || artifactCount > 0;

        if (!anyOrphans)
            return;

        if (snapshot.EnableAutoRemediation && graphCount > 0)
        {
            await AutoRemediateOrphanGraphSnapshotsAsync(connection, sampleCap, cancellationToken).ConfigureAwait(false);
        }

        await LogRemediationDryRunSamplesAsync(
                connection,
                sampleCap,
                goldenCount,
                findingsCount,
                cancellationToken)
            .ConfigureAwait(false);
    }
}
